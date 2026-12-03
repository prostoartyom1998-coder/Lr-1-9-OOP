using System.Xml.Linq;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.Serialization;

public sealed class XmlDataExporter : IDataExporter
{
    public string FormatName => "XML";
    public string FileExtension => "xml";

    public string Export(IEnumerable<VaultItem> items)
    {
        var root = new XElement("VaultExport",
            new XAttribute("ExportedAt", DateTime.Now.ToString("O")),
            items.Select(item =>
            {
                var elem = new XElement("Item",
                    new XAttribute("Type", item.GetType().Name),
                    new XElement("Title", item.Title),
                    new XElement("Secret", item.ReadSecretForExport()));

                if (item is IExpirable exp && exp.ExpiresAt.HasValue)
                    elem.Add(new XElement("ExpiresAt", exp.ExpiresAt.Value.ToString("O")));

                switch (item)
                {
                    case PasswordEntry p:
                        elem.Add(new XElement("Username", p.Username));
                        elem.Add(new XElement("Url", p.Url));
                        break;
                    case LicenseKeyEntry l:
                        elem.Add(new XElement("ProductName", l.ProductName));
                        elem.Add(new XElement("MaxActivations", l.MaxActivations));
                        break;
                    case SecureNoteEntry n:
                        elem.Add(new XElement("Tags", n.Tags));
                        elem.Add(new XElement("IsPinned", n.IsPinned));
                        break;
                }
                return elem;
            }));

        return new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root).ToString();
    }

    public IEnumerable<VaultItem> Import(string rawContent)
    {
        var doc = XDocument.Parse(rawContent);
        var result = new List<VaultItem>();

        foreach (var elem in doc.Root?.Elements("Item") ?? [])
        {
            string type = elem.Attribute("Type")?.Value ?? string.Empty;
            string title = elem.Element("Title")?.Value ?? string.Empty;
            string secret = elem.Element("Secret")?.Value ?? string.Empty;
            DateTime? expiresAt = DateTime.TryParse(elem.Element("ExpiresAt")?.Value, out var dt) ? dt : null;

            VaultItem item = type switch
            {
                nameof(PasswordEntry) => new PasswordEntry(
                    title,
                    elem.Element("Username")?.Value ?? "",
                    secret,
                    elem.Element("Url")?.Value ?? "",
                    expiresAt),
                nameof(LicenseKeyEntry) => new LicenseKeyEntry(
                    title,
                    elem.Element("ProductName")?.Value ?? "",
                    secret,
                    int.TryParse(elem.Element("MaxActivations")?.Value, out int act) ? act : 1,
                    expiresAt),
                nameof(SecureNoteEntry) => new SecureNoteEntry(
                    title,
                    secret,
                    elem.Element("Tags")?.Value ?? "",
                    bool.TryParse(elem.Element("IsPinned")?.Value, out bool pin) && pin),
                _ => throw new NotSupportedException($"Непідтримуваний тип запису у XML: {type}")
            };
            result.Add(item);
        }

        return result;
    }
}