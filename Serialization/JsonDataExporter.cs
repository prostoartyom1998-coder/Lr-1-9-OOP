using System.Text.Json;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.Serialization;

public sealed class JsonDataExporter : IDataExporter
{
    public string FormatName => "JSON";
    public string FileExtension => "json";

    private sealed class TransferRecord
    {
        public string Type { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Secret { get; set; } = string.Empty;
        public string Field1 { get; set; } = string.Empty;
        public string Field2 { get; set; } = string.Empty;
        public int IntField { get; set; }
        public bool BoolField { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public string Export(IEnumerable<VaultItem> items)
    {
        var dtoList = items.Select(item =>
        {
            var dto = new TransferRecord
            {
                Type = item.GetType().Name,
                Title = item.Title,
                Secret = item.ReadSecretForExport(),
                ExpiresAt = (item as IExpirable)?.ExpiresAt
            };

            switch (item)
            {
                case PasswordEntry p:
                    dto.Field1 = p.Username;
                    dto.Field2 = p.Url;
                    break;
                case LicenseKeyEntry l:
                    dto.Field1 = l.ProductName;
                    dto.IntField = l.MaxActivations;
                    break;
                case SecureNoteEntry n:
                    dto.Field1 = n.Tags;
                    dto.BoolField = n.IsPinned;
                    break;
            }
            return dto;
        }).ToList();

        return JsonSerializer.Serialize(dtoList, new JsonSerializerOptions { WriteIndented = true });
    }

    public IEnumerable<VaultItem> Import(string rawContent)
    {
        var dtoList = JsonSerializer.Deserialize<List<TransferRecord>>(rawContent) ?? [];
        var result = new List<VaultItem>();

        foreach (var dto in dtoList)
        {
            VaultItem item = dto.Type switch
            {
                nameof(PasswordEntry) => new PasswordEntry(dto.Title, dto.Field1, dto.Secret, dto.Field2, dto.ExpiresAt),
                nameof(LicenseKeyEntry) => new LicenseKeyEntry(dto.Title, dto.Field1, dto.Secret, Math.Max(1, dto.IntField), dto.ExpiresAt),
                nameof(SecureNoteEntry) => new SecureNoteEntry(dto.Title, dto.Secret, dto.Field1, dto.BoolField),
                _ => throw new NotSupportedException($"Непідтримуваний тип запису у JSON: {dto.Type}")
            };
            result.Add(item);
        }

        return result;
    }
}