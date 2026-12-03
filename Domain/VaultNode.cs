namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Абстрактний корінь усієї ієрархії об'єктів сховища (як окремих записів, так і груп/папок).
/// </summary>
public abstract class VaultNode
{
    private readonly Guid _id;
    private readonly DateTime _createdAt;

    protected string _title = string.Empty;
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
                throw new ArgumentException("Назва вузла не може бути порожньою.");
            _title = value.Trim();
            _updatedAt = DateTime.Now;
        }
    }

    protected VaultNode()
    {
        _id = Guid.NewGuid();
        _title = "Новий вузол";
        _createdAt = DateTime.Now;
        _updatedAt = _createdAt;
    }

    protected VaultNode(string title)
    {
        _id = Guid.NewGuid();
        Title = title;
        _createdAt = DateTime.Now;
        _updatedAt = _createdAt;
    }

    protected VaultNode(VaultNode other)
    {
        ArgumentNullException.ThrowIfNull(other);
        _id = Guid.NewGuid();
        _title = $"{other._title} (Копія)";
        _createdAt = DateTime.Now;
        _updatedAt = _createdAt;
    }

    public abstract string GetCategory();
    public abstract string GetPrimaryTarget();

    /// <summary>
    /// Віртуальний метод поліморфного виведення інформації про будь-який вузол дерева.
    /// </summary>
    public virtual string Show(bool revealSecret = false)
    {
        return $"[{GetCategory()}] {_title} | {GetPrimaryTarget()}";
    }
}