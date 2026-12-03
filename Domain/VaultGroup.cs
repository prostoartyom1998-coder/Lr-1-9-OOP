using ZeroKnowledgeVault.Application;

namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Абстрактний клас-група (вузол-контейнер у патерні Composite).
/// Агрегує дочірні об'єкти VaultNode (як окремі записи, так і вкладені підгрупи).
/// </summary>
public abstract class VaultGroup : VaultNode
{
    private string _owner = string.Empty;
    protected readonly List<VaultNode> _children = [];

    public string Owner
    {
        get => _owner;
        set
        {
            _owner = value?.Trim() ?? "Адміністратор";
            _updatedAt = DateTime.Now;
        }
    }

    public IReadOnlyList<VaultNode> Children => _children.AsReadOnly();

    protected VaultGroup(string title, string owner) : base(title)
    {
        Owner = owner;
        LifecycleLogger.Log($"[VaultGroup:{Id.ToString()[..8]}] Створено групу '{_title}' (Відповідальний: {_owner}).");
    }

    protected VaultGroup(VaultGroup other) : base(other)
    {
        _owner = other._owner;
        foreach (var child in other._children)
        {
            if (child is VaultItem item)
                _children.Add(item.Clone());
        }
    }

    /// <summary>
    /// Включення об'єкта (запису або підгрупи) у групу.
    /// </summary>
    public virtual void Insert(VaultNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (ReferenceEquals(this, node))
            throw new InvalidOperationException("Група не може містити саму себе.");

        _children.Add(node);
        _updatedAt = DateTime.Now;
        LifecycleLogger.Log($"[VaultGroup:'{_title}'] Додано вузол [{node.GetCategory()}] '{node.Title}'.");
    }

    /// <summary>
    /// Видалення дочірнього вузла з групи (рекурсивно шукає в підгрупах).
    /// </summary>
    public virtual bool Remove(VaultNode node)
    {
        if (_children.Remove(node))
        {
            _updatedAt = DateTime.Now;
            LifecycleLogger.Log($"[VaultGroup:'{_title}'] Видалено вузол '{node.Title}'.");
            return true;
        }

        foreach (var subGroup in _children.OfType<VaultGroup>())
        {
            if (subGroup.Remove(node))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Рекурсивний підрахунок усіх кінцевих записів (VaultItem) у групі та її підгрупах.
    /// </summary>
    public int GetTotalItemsCount()
    {
        int count = 0;
        foreach (var child in _children)
        {
            if (child is VaultItem) count++;
            else if (child is VaultGroup group) count += group.GetTotalItemsCount();
        }
        return count;
    }

    public override string Show(bool revealSecret = false)
    {
        return $"📁 [{GetCategory()}] {_title} | Власник: {_owner} | Елементів усередині: {GetTotalItemsCount()}";
    }
}