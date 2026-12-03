using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;

namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Базовий запис у сховищі паролів із перевантаженням операторів рівності та порівняння.
/// </summary>
public class VaultItem : IEquatable<VaultItem>
{
    private readonly Guid _id;
    private string _title = string.Empty;
    private string _username = string.Empty;
    private string _secretValue = string.Empty;
    private readonly DateTime _createdAt;

    public Guid Id => _id;

    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Назва запису не може бути порожньою.");
            _title = value.Trim();
        }
    }

    public string Username
    {
        get => _username;
        set => _username = value?.Trim() ?? string.Empty;
    }

    public DateTime CreatedAt => _createdAt;

    public VaultItem()
    {
        _id = Guid.NewGuid();
        _title = "Новий запис";
        _username = "user@example.com";
        _secretValue = "********";
        _createdAt = DateTime.Now;

        LifecycleLogger.Log($"[VaultItem:{_id.ToString()[..8]}] Конструктор БЕЗ параметрів -> '{_title}'.");
    }

    public VaultItem(string title, string username, string secretValue)
    {
        _id = Guid.NewGuid();
        Title = title;
        _username = username?.Trim() ?? string.Empty;
        _secretValue = secretValue ?? string.Empty;
        _createdAt = DateTime.Now;

        LifecycleLogger.Log($"[VaultItem:{_id.ToString()[..8]}] Конструктор З ПАРАМЕТРАМИ -> '{_title}'.");
    }

    public VaultItem(VaultItem other)
    {
        ArgumentNullException.ThrowIfNull(other);

        _id = Guid.NewGuid();
        _title = $"{other._title} (Копія)";
        _username = other._username;
        _secretValue = other._secretValue;
        _createdAt = DateTime.Now;

        LifecycleLogger.Log($"[VaultItem:{_id.ToString()[..8]}] Конструктор КОПІЮВАННЯ з [{other._id.ToString()[..8]}] -> '{_title}'.");
    }

    public void UpdateSecret(string newSecret, SecureKey activeKey)
    {
        ArgumentNullException.ThrowIfNull(activeKey);
        ObjectDisposedException.ThrowIf(activeKey.IsDisposed, activeKey);

        _secretValue = newSecret;
        LifecycleLogger.Log($"[VaultItem:{_id.ToString()[..8]}] Секрет оновлено під захистом ключа [{activeKey.KeyId.ToString()[..8]}].");
    }

    public string GetMaskedView() =>
        $"[{_id.ToString()[..8]}] {_title} | Логін: {_username} | Секрет: •••••••• | {_createdAt:HH:mm:ss}";

    public string GetDetailedView() =>
        $"[{_id.ToString()[..8]}] {_title} | Логін: {_username} | Секрет: {_secretValue} | {_createdAt:HH:mm:ss}";

    // ===== ПЕРЕВАНТАЖЕННЯ ОПЕРАТОРІВ (Лабораторна №2) =====

    /// <summary>
    /// Два записи вважаються логічними дублікатами, якщо збігаються їхні Назва та Логін (без урахування регістру).
    /// </summary>
    public bool Equals(VaultItem? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return string.Equals(_title, other._title, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(_username, other._username, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj) => Equals(obj as VaultItem);

    public override int GetHashCode() =>
        HashCode.Combine(_title.ToLowerInvariant(), _username.ToLowerInvariant());

    public static bool operator ==(VaultItem? left, VaultItem? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(VaultItem? left, VaultItem? right) => !(left == right);

    /// <summary>
    /// Порівняння за часом створення (старіший запис вважається "меншим").
    /// </summary>
    public static bool operator <(VaultItem left, VaultItem right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return left._createdAt < right._createdAt;
    }

    public static bool operator >(VaultItem left, VaultItem right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return left._createdAt > right._createdAt;
    }
}