using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.Domain;

public class SecureNoteEntry : VaultItem, IValidatable
{
    private string _tags = string.Empty;
    private bool _isPinned;

    public string Tags
    {
        get => _tags;
        set { _tags = value?.Trim() ?? string.Empty; _updatedAt = DateTime.Now; }
    }

    public bool IsPinned
    {
        get => _isPinned;
        set { _isPinned = value; _updatedAt = DateTime.Now; }
    }

    public SecureNoteEntry() : base()
    {
        _tags = "#general";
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

    public bool Validate(out string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(_secretValue))
        {
            errorMessage = "Текст секретної нотатки не може бути порожнім.";
            return false;
        }
        errorMessage = string.Empty;
        return true;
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