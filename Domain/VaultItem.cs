using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;

namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Базовий запис у сховищі паролів. Демонструє інкапсуляцію та життєвий цикл об'єкта.
/// </summary>
public class VaultItem
{
    private readonly Guid _id;
    private string _title;
    private string _username;
    private string _secretValue;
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

    /// <summary>
    /// 1. Конструктор без параметрів (ініціалізація значеннями за замовчуванням).
    /// </summary>
    public VaultItem()
    {
        _id = Guid.NewGuid();
        _title = "Новий запис";
        _username = "user@example.com";
        _secretValue = "********";
        _createdAt = DateTime.Now;

        LifecycleLogger.Log($"[VaultItem:{_id.ToString()[..8]}] Конструктор БЕЗ параметрів -> '{_title}'.");
    }

    /// <summary>
    /// 2. Конструктор з параметрами.
    /// </summary>
    public VaultItem(string title, string username, string secretValue)
    {
        _id = Guid.NewGuid();
        Title = title; // Використовуємо властивість для валідації
        _username = username?.Trim() ?? string.Empty;
        _secretValue = secretValue ?? string.Empty;
        _createdAt = DateTime.Now;

        LifecycleLogger.Log($"[VaultItem:{_id.ToString()[..8]}] Конструктор З ПАРАМЕТРАМИ -> '{_title}'.");
    }

    /// <summary>
    /// 3. Конструктор копіювання (створює глибоку копію запису з новим унікальним ID).
    /// </summary>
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

    /// <summary>
    /// Безпечне оновлення секрету тільки за наявності активного незнищеного майстер-ключа.
    /// </summary>
    public void UpdateSecret(string newSecret, SecureKey activeKey)
    {
        ArgumentNullException.ThrowIfNull(activeKey);
        ObjectDisposedException.ThrowIf(activeKey.IsDisposed, activeKey);

        _secretValue = newSecret;
        LifecycleLogger.Log($"[VaultItem:{_id.ToString()[..8]}] Секрет оновлено під захистом ключа [{activeKey.KeyId.ToString()[..8]}].");
    }

    /// <summary>
    /// Метод для делегата: повертає масковане подання (Zero-Knowledge перегляд).
    /// </summary>
    public string GetMaskedView()
    {
        return $"ID: {_id.ToString()[..8]} | Назва: {_title} | Логін: {_username} | Секрет: •••••••• | Створено: {_createdAt:g}";
    }

    /// <summary>
    /// Метод для делегата: повертає повне подання з відкритим секретом.
    /// </summary>
    public string GetDetailedView()
    {
        return $"ID: {_id.ToString()[..8]} | Назва: {_title} | Логін: {_username} | Секрет: {_secretValue} | Створено: {_createdAt:g}";
    }
}