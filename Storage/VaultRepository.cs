using System.Collections;
using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Domain;

namespace ZeroKnowledgeVault.Storage;

/// <summary>
/// Узагальнений контейнер-колекція (Generic) для роботи з типізованими записами сховища.
/// Реалізує сортування, пошук за предикатом та переміщення елементів між контейнерами.
/// </summary>
public class VaultRepository<T> : IEnumerable<T> where T : VaultItem
{
    private readonly List<T> _items = [];
    public string RepositoryName { get; }

    public int Count => _items.Count;

    public VaultRepository(string repositoryName = "Основний репозиторій")
    {
        RepositoryName = repositoryName;
    }

    public T this[int index]
    {
        get
        {
            if (index < 0 || index >= _items.Count)
                throw new IndexOutOfRangeException($"Індекс {index} виходить за межі '{RepositoryName}'.");
            return _items[index];
        }
    }

    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_items.Any(x => x == item))
            throw new InvalidOperationException($"Елемент '{item.Title}' вже існує в '{RepositoryName}'.");

        _items.Add(item);
    }

    public void AddRange(IEnumerable<T> items)
    {
        foreach (var item in items)
            Add(item);
    }

    public bool Remove(T item) => _items.Remove(item);

    public void Clear() => _items.Clear();

    /// <summary>
    /// Пошук першого елемента, що задовольняє умову предиката (аналог find_if).
    /// </summary>
    public T? FindFirst(Predicate<T> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return _items.Find(match);
    }

    /// <summary>
    /// Переміщує всі елементи, що відповідають умові, в інший узагальнений контейнер (аналог remove_copy_if + erase).
    /// </summary>
    public int TransferMatchingTo(VaultRepository<T> destination, Predicate<T> condition)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(condition);

        var matched = _items.Where(x => condition(x)).ToList();
        int movedCount = 0;

        foreach (var item in matched)
        {
            _items.Remove(item);
            destination.Add(item);
            movedCount++;
        }

        LifecycleLogger.Log($"[Generic Repo] Переміщено {movedCount} елементів з '{RepositoryName}' у '{destination.RepositoryName}'.");
        return movedCount;
    }

    /// <summary>
    /// Сортування за зростанням із використанням перевантажених операторів < та > з ЛР №2.
    /// </summary>
    public void SortAscending()
    {
        _items.Sort((a, b) => a < b ? -1 : (a > b ? 1 : 0));
        LifecycleLogger.Log($"[Generic Repo:'{RepositoryName}'] Відсортовано за зростанням (оператор <).");
    }

    /// <summary>
    /// Сортування за спаданням (за назвою або власним компаратором).
    /// </summary>
    public void SortDescending(Comparison<T>? comparer = null)
    {
        if (comparer != null)
            _items.Sort(comparer);
        else
            _items.Sort((a, b) => string.Compare(b.Title, a.Title, StringComparison.OrdinalIgnoreCase));

        LifecycleLogger.Log($"[Generic Repo:'{RepositoryName}'] Відсортовано за спаданням.");
    }

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}