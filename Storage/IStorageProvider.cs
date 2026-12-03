using ZeroKnowledgeVault.Domain;

namespace ZeroKnowledgeVault.Storage;

/// <summary>
/// Інтерфейс для збереження та завантаження зашифрованого сховища (Zero-Knowledge).
/// </summary>
public interface IStorageProvider
{
    void SaveVault(string filePath, VaultFolder rootFolder, string masterPassword);
    VaultFolder LoadVault(string filePath, string masterPassword);
}