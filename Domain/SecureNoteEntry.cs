namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Спеціалізований запис: зашифрована секретна нотатка (наприклад, seed-фрази або резервні коди).
/// </summary>
public class SecureNoteEntry : VaultItem
{
    private string _tags = string.Empty;
    private bool _isPinned;

    public string Tags
    {
        get => _tags;
        set
        {
            _tags = value?.Trim() ?? string.Empty;
            _updatedAt = DateTime.Now;
        }
    }

    public bool IsPinned
    {
        get => _isPinned;
        set
        {
            _isPinned = value;
            _updatedAt = DateTime.Now;
        }
    }

    public SecureNoteEntry() : base()
    {
        _tags = "#general";
        _isPinned = false;
    }

    public SecureNoteEntry(string title, string noteContent, string tags, bool isPinned)
        : base(title, noteContent)
    {
        Tags = tags;
        IsPinned = isPinned;
    }

    public SecureNoteEntry(SecureNoteEntry other) : base(other)
    {
        _tags = other._tags;
        _isPinned = other._isPinned;
    }

    public override string GetCategory() => "Нотатка";

    public override string GetPrimaryTarget() =>
        $"{(IsPinned ? "📌 " : "")}Теги: {(string.IsNullOrEmpty(_tags) ? "без тегів" : _tags)}";

    public override string Show(bool revealSecret = false)
    {
        string text = revealSecret ? _secretValue : "[Зашифрований текст нотатки]";
        return $"[Нотатка] {_title} | {GetPrimaryTarget()} | Вміст: {text}";
    }

    public override VaultItem Clone() => new SecureNoteEntry(this);
}