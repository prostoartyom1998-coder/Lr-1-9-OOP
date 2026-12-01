using System.Security.Cryptography;
using System.Text;
using ZeroKnowledgeVault.Application;

namespace ZeroKnowledgeVault.Crypto;

/// <summary>
/// Інкапсулює криптографічний майстер-ключ у пам'яті з гарантованим затиранням при знищенні.
/// </summary>
public sealed class SecureKey : IDisposable
{
    private readonly byte[] _keyBytes;
    private bool _disposed;

    public Guid KeyId { get; }
    public bool IsDisposed => _disposed;

    /// <summary>
    /// Конструктор без параметрів: генерує випадковий тимчасовий 256-бітний ключ.
    /// </summary>
    public SecureKey()
    {
        KeyId = Guid.NewGuid();
        _keyBytes = RandomNumberGenerator.GetBytes(32);
        LifecycleLogger.Log($"[SecureKey:{KeyId.ToString()[..8]}] Викликано конструктор БЕЗ параметрів (згенеровано випадковий 256-бітний ключ).");
    }

    /// <summary>
    /// Конструктор з параметрами: отримує похідний ключ із майстер-пароля за стандартом PBKDF2-SHA256.
    /// </summary>
    public SecureKey(string masterPassword, byte[] salt)
    {
        if (string.IsNullOrWhiteSpace(masterPassword))
            throw new ArgumentException("Майстер-пароль не може бути порожнім.", nameof(masterPassword));
        if (salt == null || salt.Length < 16)
            throw new ArgumentException("Сіль повинна містити щонайменше 16 байтів.", nameof(salt));

        KeyId = Guid.NewGuid();
        _keyBytes = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(masterPassword),
            salt,
            iterations: 100_000,
            HashAlgorithmName.SHA256,
            outputLength: 32);

        LifecycleLogger.Log($"[SecureKey:{KeyId.ToString()[..8]}] Викликано конструктор З ПАРАМЕТРАМИ (PBKDF2 ключ створено).");
    }

    /// <summary>
    /// Повертає копію байтів ключа тільки для внутрішніх криптографічних операцій.
    /// </summary>
    public byte[] ExposeKeyCopy()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        byte[] copy = new byte[_keyBytes.Length];
        Buffer.BlockCopy(_keyBytes, 0, copy, 0, _keyBytes.Length);
        return copy;
    }

    /// <summary>
    /// Детерміноване очищення ключа з оперативної пам'яті (Dispose pattern).
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    private void Dispose(bool disposing)
    {
        if (_disposed) return;

        // Затираємо байти ключа нулями в пам'яті, щоб уникнути витоку через дампи RAM
        CryptographicOperations.ZeroMemory(_keyBytes);
        _disposed = true;

        string source = disposing ? "Dispose() (ручне очищення)" : "~SecureKey() (фіналізатор GC)";
        LifecycleLogger.Log($"[SecureKey:{KeyId.ToString()[..8]}] Пам'ять ключа затерто нулями через {source}.");
    }

    /// <summary>
    /// Фіналізатор (аналог деструктора): спрацює при збиранні сміття, якщо забули викликати Dispose().
    /// </summary>
    ~SecureKey()
    {
        Dispose(disposing: false);
    }
}