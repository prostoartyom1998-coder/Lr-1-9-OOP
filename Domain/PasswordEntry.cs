using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.Domain;

public class PasswordEntry : VaultItem, IExpirable, IValidatable
{
    private string _username = string.Empty;
    private string _url = string.Empty;

    public string Username
    {
        get => _username;
        set { _username = value?.Trim() ?? string.Empty; _updatedAt = DateTime.Now; }
    }

    public string Url
    {
        get => _url;
        set { _url = value?.Trim() ?? string.Empty; _updatedAt = DateTime.Now; }
    }

    public DateTime? ExpiresAt { get; set; }

    public int StrengthScore => CalculateStrength(_secretValue);

    public PasswordEntry() : base()
    {
        _username = "user@domain.com";
        _url = "https://example.com";
    }

    public PasswordEntry(string title, string username, string password, string url, DateTime? expiresAt = null)
        : base(title, password)
    {
        Username = username;
        Url = url;
        ExpiresAt = expiresAt;
    }

    public PasswordEntry(PasswordEntry other) : base(other)
    {
        _username = other._username;
        _url = other._url;
        ExpiresAt = other.ExpiresAt;
    }

    public bool IsExpired() => ExpiresAt.HasValue && ExpiresAt.Value.Date < DateTime.Today;

    public int? GetDaysRemaining() =>
        ExpiresAt.HasValue ? (ExpiresAt.Value.Date - DateTime.Today).Days : null;

    public bool Validate(out string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(_username))
        {
            errorMessage = "Логін користувача не може бути порожнім.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(_secretValue) || _secretValue.Length < 4)
        {
            errorMessage = "Пароль повинен містити щонайменше 4 символи.";
            return false;
        }
        errorMessage = string.Empty;
        return true;
    }

    public override string GetCategory() => "Пароль";
    public override string GetPrimaryTarget() => $"{_username} ({_url})";

    public override string Show(bool revealSecret = false)
    {
        string pass = revealSecret ? _secretValue : "••••••••";
        string expBadge = IsExpired() ? " [ПРОСТРОЧЕНО!]" : ExpiresAt.HasValue ? $" [Діє до: {ExpiresAt:dd.MM.yyyy}]" : "";
        return $"[Пароль] {_title} | Логін: {_username} | Пароль: {pass} | Надійність: {StrengthScore}/100{expBadge}";
    }

    public override VaultItem Clone() => new PasswordEntry(this);

    private static int CalculateStrength(string pass)
    {
        if (string.IsNullOrEmpty(pass)) return 0;
        int score = Math.Min(pass.Length * 5, 50);
        if (pass.Any(char.IsUpper)) score += 15;
        if (pass.Any(char.IsDigit)) score += 15;
        if (pass.Any(ch => !char.IsLetterOrDigit(ch))) score += 20;
        return Math.Min(score, 100);
    }
}