using System.Collections;

namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Конкретний клас-група (папка сховища), що реалізує ітератор для рекурсивного обходу елементів.
/// </summary>
public class VaultFolder : VaultGroup, IEnumerable<VaultNode>
{
    private string _description = string.Empty;

    public string Description
    {
        get => _description;
        set
        {
            _description = value?.Trim() ?? string.Empty;
            _updatedAt = DateTime.Now;
        }
    }

    public VaultFolder(string title, string owner, string description = "")
        : base(title, owner)
    {
        Description = description;
    }

    public override string GetCategory() => "Папка";

    public override string GetPrimaryTarget() =>
        $"Власник: {Owner} | Записів: {GetTotalItemsCount()}{(string.IsNullOrEmpty(_description) ? "" : $" ({_description})")}";

    /// <summary>
    /// Спеціалізований метод-ітератор (вимога Лабораторної роботи №5).
    /// Рекурсивно обходить усі об'єкти в групі та виконує передану процедуру action для тих, що задовольняють умову filter.
    /// </summary>
    public void ForEach(Action<VaultNode> action, Predicate<VaultNode>? filter = null)
    {
        ArgumentNullException.ThrowIfNull(action);

        foreach (var child in _children)
        {
            if (filter == null || filter(child))
            {
                action(child);
            }

            // Якщо дочірній елемент сам є папкою — рекурсивно запускаємо ітератор усередині неї
            if (child is VaultFolder subFolder)
            {
                subFolder.ForEach(action, filter);
            }
        }
    }

    /// <summary>
    /// Повертає всі кінцеві записи VaultItem із поточної папки та всіх вкладених підпапок.
    /// </summary>
    public List<VaultItem> GetAllItemsRecursive()
    {
        var collected = new List<VaultItem>();
        ForEach(node =>
        {
            if (node is VaultItem item)
                collected.Add(item);
        });
        return collected;
    }

    /// <summary>
    /// Стандартний ітератор C# (yield return) для підтримки циклу foreach по дереву.
    /// </summary>
    public IEnumerator<VaultNode> GetEnumerator()
    {
        foreach (var child in _children)
        {
            yield return child;
            if (child is VaultFolder subFolder)
            {
                foreach (var subChild in subFolder)
                    yield return subChild;
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}