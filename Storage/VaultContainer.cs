using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Domain;

namespace ZeroKnowledgeVault.Storage;

/// <summary>
/// Контейнер поліморфних записів сховища з підтримкою пошуку, редагування та сортування.
/// </summary>
public class VaultContainer
{
    private readonly List<VaultItem> _items = [];

    public int Count => _items.Count;

    public VaultItem this[int index]
    {
        get
        {
            if (index < 0 || index >= _items.Count)
                throw new IndexOutOfRangeException($"Індекс {index} виходить за межі сховища.");
            return _items[index];
        }
    }

    public VaultItem? this[string title] =>
        _items.FirstOrDefault(x => string.Equals(x.Title, title?.Trim(), StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<VaultItem> GetAll() => _items.AsReadOnly();

    public static VaultContainer operator +(VaultContainer vault, VaultItem item)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(item);

        if (vault._items.Any(existing => existing == item))
            throw new InvalidOperationException($"Запис '{item.Title}' ({item.GetCategory()}) вже існує у сховищі.");

        vault._items.Add(item);
        LifecycleLogger.Log($"[VaultContainer] Додано [{item.GetCategory()}] '{item.Title}'.");
        return vault;
    }

    public static VaultContainer operator -(VaultContainer vault, VaultItem item)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(item);

        if (vault._items.Remove(item))
            LifecycleLogger.Log($"[VaultContainer] Видалено [{item.GetCategory()}] '{item.Title}'.");
        return vault;
    }

    public static bool operator !(VaultContainer vault) => vault._items.Count == 0;

    // ===== МЕТОДИ ПОШУКУ, РЕДАГУВАННЯ ТА СОРТУВАННЯ (Лабораторна №3) =====

    public void ReplaceAt(int index, VaultItem updatedItem)
    {
        if (index < 0 || index >= _items.Count)
            throw new IndexOutOfRangeException("Некоректний індекс для редагування.");
        ArgumentNullException.ThrowIfNull(updatedItem);

        _items[index] = updatedItem;
        LifecycleLogger.Log($"[VaultContainer] Відредаговано запис #{index}: '{updatedItem.Title}'.");
    }

    public IEnumerable<VaultItem> Search(string? query, string? category = null)
    {
        IEnumerable<VaultItem> result = _items;

        if (!string.IsNullOrWhiteSpace(category) && category != "Усі категорії")
        {
            result = result.Where(x => x.GetCategory() == category);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            string q = query.Trim();
            result = result.Where(x =>
                x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                x.GetPrimaryTarget().Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        return result.ToList();
    }

    public void SortByTitle(bool ascending = true)
    {
        _items.Sort((a, b) => ascending
            ? string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase)
            : string.Compare(b.Title, a.Title, StringComparison.OrdinalIgnoreCase));
        LifecycleLogger.Log($"[VaultContainer] Відсортовано за назвою ({(ascending ? "А->Я" : "Я->А")}).");
    }

    public void SortByCategory()
    {
        _items.Sort((a, b) => string.Compare(a.GetCategory(), b.GetCategory(), StringComparison.OrdinalIgnoreCase));
        LifecycleLogger.Log("[VaultContainer] Відсортовано за категорією записів.");
    }

    public void SortByCreatedDate(bool ascending = true)
    {
        _items.Sort((a, b) => ascending ? (a < b ? -1 : 1) : (a > b ? -1 : 1));
        LifecycleLogger.Log("[VaultContainer] Відсортовано за датою створення.");
    }
}