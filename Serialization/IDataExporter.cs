using ZeroKnowledgeVault.Domain;

namespace ZeroKnowledgeVault.Serialization;

/// <summary>
/// Інтерфейс для розширюваного експорту та імпорту даних сховища (JSON, XML тощо).
/// </summary>
public interface IDataExporter
{
    string FormatName { get; }
    string FileExtension { get; }
    string Export(IEnumerable<VaultItem> items);
    IEnumerable<VaultItem> Import(string rawContent);
}