using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;

namespace ZeroKnowledgeVault.Domain;

public abstract class VaultItem : IEquatable<VaultItem>
{
    private static readonly List<VaultItem> _globalRegistry = [];
    public static int TotalCreatedCount => _globalRegistry.Count;
    public static IReadOnlyList<VaultItem> Registry => _globalRegistry.AsReadOnly();

    private readonly Guid _id;
    private readonly DateTime _createdAt;

    protected string _title = string.Empty;
    protected string _secretValue = string.Empty;
    protected DateTime _updatedAt;

    public Guid Id => _id;
    public DateTime CreatedAt => _createdAt;
    public DateTime UpdatedAt => _updatedAt;

    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Назва запису не може бути порожньою.");
            _title = value.Trim();
            _updatedAt = DateTime.Now;
        }
    }

    protected VaultItem()
    {
        _id = Guid.NewGuid();
        _title = "Без назви";
        _secretValue = string.Empty;
        _createdAt = DateTime.Now;
        _updatedAt = _createdAt;
        RegisterInstance();
    }

    protected VaultItem(string title, string secretValue)
    {
        _id = Guid.NewGuid();
        Title = title;
        _secretValue = secretValue ?? string.Empty;
        _createdAt = DateTime.Now;
        _updatedAt = _createdAt;
        RegisterInstance();
    }

    protected VaultItem(VaultItem other)
    {
        ArgumentNullException.ThrowIfNull(other);
        _id = Guid.NewGuid();
        _title = $"{other._title} (Копія)";
        _secretValue = other._secretValue;
        _createdAt = DateTime.Now;
        _updatedAt = _createdAt;
        RegisterInstance();
    }

    private void RegisterInstance()
    {
        _globalRegistry.Add(this);
        LifecycleLogger.Log($"[{GetCategory()}:{_id.ToString()[..8]}] Створено екземпляр (усього в реєстрі: {TotalCreatedCount}).");
    }

    public static string GetRegistryReport()
    {
        if (_globalRegistry.Count == 0) return "Статичний реєстр порожній.";
        var lines = _globalRegistry.Select((item, idx) =>
            $"{idx + 1}. [{item.GetCategory()}] {item.Title} (ID: {item.Id.ToString()[..8]})");
        return $"Усього створено екземплярів: {TotalCreatedCount}\n" + string.Join("\n", lines);
    }

    /// <summary>
    /// Внутрішній метод читання секрету для експорту та шифрування (не публічна властивість).
    /// </summary>
    internal string ReadSecretForExport() => _secretValue;

    public void UpdateSecret(string newSecret, SecureKey? activeKey = null)
    {
        if (activeKey != null)
            ObjectDisposedException.ThrowIf(activeKey.IsDisposed, activeKey);

        _secretValue = newSecret ?? string.Empty;
        _updatedAt = DateTime.Now;
        LifecycleLogger.Log($"[{GetCategory()}:{_id.ToString()[..8]}] Секрет оновлено.");
    }

    public abstract string GetCategory();
    public abstract string GetPrimaryTarget();
    public abstract VaultItem Clone();

    public virtual string Show(bool revealSecret = false)
    {
        string secretDisplay = revealSecret ? _secretValue : "••••••••";
        return $"[{GetCategory()}] {_title} | {GetPrimaryTarget()} | Секрет: {secretDisplay}";
    }

    public bool Equals(VaultItem? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return GetCategory() == other.GetCategory() &&
               string.Equals(_title, other._title, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(GetPrimaryTarget(), other.GetPrimaryTarget(), StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj) => Equals(obj as VaultItem);
    public override int GetHashCode() =>
        HashCode.Combine(GetCategory(), _title.ToLowerInvariant(), GetPrimaryTarget().ToLowerInvariant());

    public static bool operator ==(VaultItem? left, VaultItem? right) => left is null ? right is null : left.Equals(right);
    public static bool operator !=(VaultItem? left, VaultItem? right) => !(left == right);
    public static bool operator <(VaultItem left, VaultItem right) => left._createdAt < right._createdAt;
    public static bool operator >(VaultItem left, VaultItem right) => left._createdAt > right._createdAt;
}