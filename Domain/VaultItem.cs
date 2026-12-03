using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;

namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Абстрактний базовий клас для кінцевих записів сховища (листя дерева Composite).
/// </summary>
public abstract class VaultItem : VaultNode, IEquatable<VaultItem>
{
    private static readonly List<VaultItem> _globalRegistry = [];
    public static int TotalCreatedCount => _globalRegistry.Count;
    public static IReadOnlyList<VaultItem> Registry => _globalRegistry.AsReadOnly();

    protected string _secretValue = string.Empty;

    protected VaultItem() : base()
    {
        _secretValue = string.Empty;
        RegisterInstance();
    }

    protected VaultItem(string title, string secretValue) : base(title)
    {
        _secretValue = secretValue ?? string.Empty;
        RegisterInstance();
    }

    protected VaultItem(VaultItem other) : base(other)
    {
        _secretValue = other._secretValue;
        RegisterInstance();
    }

    private void RegisterInstance()
    {
        _globalRegistry.Add(this);
        LifecycleLogger.Log($"[{GetCategory()}:{Id.ToString()[..8]}] Створено запис '{_title}' (усього в реєстрі: {TotalCreatedCount}).");
    }

    public static string GetRegistryReport()
    {
        if (_globalRegistry.Count == 0) return "Статичний реєстр порожній.";
        var lines = _globalRegistry.Select((item, idx) =>
            $"{idx + 1}. [{item.GetCategory()}] {item.Title} (ID: {item.Id.ToString()[..8]})");
        return $"Усього створено екземплярів: {TotalCreatedCount}\n" + string.Join("\n", lines);
    }

    internal string ReadSecretForExport() => _secretValue;

    public void UpdateSecret(string newSecret, SecureKey? activeKey = null)
    {
        if (activeKey != null)
            ObjectDisposedException.ThrowIf(activeKey.IsDisposed, activeKey);

        _secretValue = newSecret ?? string.Empty;
        _updatedAt = DateTime.Now;
        LifecycleLogger.Log($"[{GetCategory()}:{Id.ToString()[..8]}] Секрет оновлено.");
    }

    public abstract VaultItem Clone();

    public override string Show(bool revealSecret = false)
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
    public static bool operator <(VaultItem left, VaultItem right) => left.CreatedAt < right.CreatedAt;
    public static bool operator >(VaultItem left, VaultItem right) => left.CreatedAt > right.CreatedAt;
}