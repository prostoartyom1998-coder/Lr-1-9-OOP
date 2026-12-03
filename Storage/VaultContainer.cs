using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Domain;

namespace ZeroKnowledgeVault.Storage;

/// <summary>
/// Абстрактний тип даних (АТД) — контейнер записів сховища з перевантаженими операціями.
/// </summary>
public class VaultContainer
{
    private readonly List<VaultItem> _items = [];

    public int Count => _items.Count;

    /// <summary>
    /// Індексатор для доступу до запису за числовим індексом.
    /// </summary>
    public VaultItem this[int index]
    {
        get
        {
            if (index < 0 || index >= _items.Count)
                throw new IndexOutOfRangeException($"Індекс {index} виходить за межі сховища (елементів: {_items.Count}).");
            return _items[index];
        }
    }

    /// <summary>
    /// Перевантажений індексатор для пошуку запису за назвою.
    /// </summary>
    public VaultItem? this[string title] =>
        _items.FirstOrDefault(x => string.Equals(x.Title, title?.Trim(), StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<VaultItem> GetAll() => _items.AsReadOnly();

    /// <summary>
    /// Оператор + (та складений +=): додає запис до сховища, якщо такого дубліката ще немає.
    /// </summary>
    public static VaultContainer operator +(VaultContainer vault, VaultItem item)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(item);

        // Використовуємо перевантажений оператор == класу VaultItem для перевірки на дублікат
        if (vault._items.Any(existing => existing == item))
        {
            throw new InvalidOperationException($"Дублікат відхилено (оператор ==): запис '{item.Title}' для '{item.Username}' вже існує.");
        }

        vault._items.Add(item);
        LifecycleLogger.Log($"[Operator +] Додано запис '{item.Title}'. Усього в сховищі: {vault._items.Count}.");
        return vault;
    }

    /// <summary>
    /// Оператор - (та складений -=): видаляє запис зі сховища.
    /// </summary>
    public static VaultContainer operator -(VaultContainer vault, VaultItem item)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(item);

        bool removed = vault._items.Remove(item);
        if (removed)
        {
            LifecycleLogger.Log($"[Operator -] Видалено запис '{item.Title}'. Залишилось: {vault._items.Count}.");
        }
        return vault;
    }

    /// <summary>
    /// Унарний оператор !: повертає true, якщо сховище порожнє.
    /// </summary>
    public static bool operator !(VaultContainer vault)
    {
        ArgumentNullException.ThrowIfNull(vault);
        return vault._items.Count == 0;
    }
}