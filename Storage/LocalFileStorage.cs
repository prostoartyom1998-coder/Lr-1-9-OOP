using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.Storage;

/// <summary>
/// Реалізація Zero-Knowledge файлового сховища на базі FileStream, PBKDF2 та AES-256-GCM.
/// На диск потрапляють лише сіль (Salt) та зашифрований потік байтів.
/// </summary>
public sealed class LocalFileStorage : IStorageProvider
{
    private static readonly byte[] MagicHeader = "ZKV1"u8.ToArray(); // Сигнатура формату файлу
    private readonly ICryptoProvider _cryptoProvider;

    public LocalFileStorage(ICryptoProvider cryptoProvider)
    {
        _cryptoProvider = cryptoProvider ?? throw new ArgumentNullException(nameof(cryptoProvider));
    }

    // DTO-модель для повної серіалізації ієрархії папок і записів у потік
    private sealed class SerializedNodeDto
    {
        public string NodeKind { get; set; } = string.Empty; // "Folder" або "Item"
        public string ItemType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string OwnerOrField1 { get; set; } = string.Empty;
        public string DescOrField2 { get; set; } = string.Empty;
        public string Secret { get; set; } = string.Empty;
        public int IntValue { get; set; }
        public bool BoolValue { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public List<SerializedNodeDto> Children { get; set; } = [];
    }

    public void SaveVault(string filePath, VaultFolder rootFolder, string masterPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(rootFolder);

        // 1. Серіалізуємо дерево в JSON-потік у пам'яті
        SerializedNodeDto rootDto = MapFolderToDto(rootFolder);
        byte[] plainJsonBytes = JsonSerializer.SerializeToUtf8Bytes(rootDto);

        // 2. Генеруємо нову випадкову 16-байтну сіль та похідний ключ із майстер-пароля
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        using var secureKey = new SecureKey(masterPassword, salt);

        // 3. Шифруємо дані за допомогою AES-256-GCM
        byte[] encryptedPayload = _cryptoProvider.Encrypt(plainJsonBytes, secureKey);

        // 4. Записуємо у файловий потік (FileStream + BinaryWriter)
        using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new BinaryWriter(fs, Encoding.UTF8);

        writer.Write(MagicHeader);                // 4 байти сигнатури
        writer.Write(salt.Length);                // Довжина солі
        writer.Write(salt);                       // 16 байт солі
        writer.Write(encryptedPayload.Length);    // Довжина шифротексту
        writer.Write(encryptedPayload);           // Зашифровані дані

        // Очищаємо відкриті байти JSON з пам'яті
        CryptographicOperations.ZeroMemory(plainJsonBytes);

        LifecycleLogger.Log($"[LocalFileStorage] Сховище зашифровано та збережено у '{Path.GetFileName(filePath)}' ({fs.Length} байт).");
    }

    public VaultFolder LoadVault(string filePath, string masterPassword)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Файл сховища не знайдено.", filePath);

        // 1. Читаємо заголовок, сіль та шифротекст із потоку FileStream
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new BinaryReader(fs, Encoding.UTF8);

        byte[] header = reader.ReadBytes(MagicHeader.Length);
        if (!header.SequenceEqual(MagicHeader))
            throw new InvalidDataException("Невірний формат файлу сховища (очікується сигнатура ZKV1).");

        int saltLength = reader.ReadInt32();
        byte[] salt = reader.ReadBytes(saltLength);

        int cipherLength = reader.ReadInt32();
        byte[] encryptedPayload = reader.ReadBytes(cipherLength);

        // 2. Відновлюємо майстер-ключ із введеного пароля та прочитаної солі
        using var secureKey = new SecureKey(masterPassword, salt);

        byte[] plainJsonBytes;
        try
        {
            // Якщо пароль невірний або файл змінено — AES-GCM викине CryptographicException
            plainJsonBytes = _cryptoProvider.Decrypt(encryptedPayload, secureKey);
        }
        catch (CryptographicException)
        {
            throw new UnauthorizedAccessException("Невірний майстер-пароль або файл сховища пошкоджено!");
        }

        try
        {
            var rootDto = JsonSerializer.Deserialize<SerializedNodeDto>(plainJsonBytes)
                          ?? throw new InvalidDataException("Порожня структура сховища.");

            VaultFolder restoredRoot = MapDtoToFolder(rootDto);
            LifecycleLogger.Log($"[LocalFileStorage] Сховище успішно розшифровано з '{Path.GetFileName(filePath)}'.");
            return restoredRoot;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainJsonBytes);
        }
    }

    private static SerializedNodeDto MapFolderToDto(VaultFolder folder)
    {
        var dto = new SerializedNodeDto
        {
            NodeKind = "Folder",
            Title = folder.Title,
            OwnerOrField1 = folder.Owner,
            DescOrField2 = folder.Description
        };

        foreach (var child in folder.Children)
        {
            if (child is VaultFolder subFolder)
            {
                dto.Children.Add(MapFolderToDto(subFolder));
            }
            else if (child is VaultItem item)
            {
                var itemDto = new SerializedNodeDto
                {
                    NodeKind = "Item",
                    ItemType = item.GetType().Name,
                    Title = item.Title,
                    Secret = item.ReadSecretForExport(),
                    ExpiresAt = (item as IExpirable)?.ExpiresAt
                };

                switch (item)
                {
                    case PasswordEntry p:
                        itemDto.OwnerOrField1 = p.Username;
                        itemDto.DescOrField2 = p.Url;
                        break;
                    case LicenseKeyEntry l:
                        itemDto.OwnerOrField1 = l.ProductName;
                        itemDto.IntValue = l.MaxActivations;
                        break;
                    case SecureNoteEntry n:
                        itemDto.OwnerOrField1 = n.Tags;
                        itemDto.BoolValue = n.IsPinned;
                        break;
                }
                dto.Children.Add(itemDto);
            }
        }

        return dto;
    }

    private static VaultFolder MapDtoToFolder(SerializedNodeDto dto)
    {
        var folder = new VaultFolder(dto.Title, dto.OwnerOrField1, dto.DescOrField2);

        foreach (var childDto in dto.Children)
        {
            if (childDto.NodeKind == "Folder")
            {
                folder.Insert(MapDtoToFolder(childDto));
            }
            else if (childDto.NodeKind == "Item")
            {
                VaultItem item = childDto.ItemType switch
                {
                    nameof(PasswordEntry) => new PasswordEntry(childDto.Title, childDto.OwnerOrField1, childDto.Secret, childDto.DescOrField2, childDto.ExpiresAt),
                    nameof(LicenseKeyEntry) => new LicenseKeyEntry(childDto.Title, childDto.OwnerOrField1, childDto.Secret, Math.Max(1, childDto.IntValue), childDto.ExpiresAt),
                    nameof(SecureNoteEntry) => new SecureNoteEntry(childDto.Title, childDto.Secret, childDto.OwnerOrField1, childDto.BoolValue),
                    _ => throw new NotSupportedException($"Невідомий тип запису: {childDto.ItemType}")
                };
                folder.Insert(item);
            }
        }

        return folder;
    }
}