namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Спеціалізований запис: логін та пароль для вебсайту або сервісу.
/// </summary>
public class PasswordEntry : VaultItem
{
    private string _username = string.Empty;
    private string _url = string.Empty;

    public string Username
    {
        get => _username;
        set
        {
            _username = value?.Trim() ?? string.Empty;
            _updatedAt = DateTime.Now;
        }
    }

    public string Url
    {
        get => _url;
        set
        {
            _url = value?.Trim() ?? string.Empty;
            _updatedAt = DateTime.Now;
        }
    }

    public int StrengthScore => CalculateStrength(_secretValue);

    public PasswordEntry() : base()
    {
        _username = "user@domain.com";
        _url = "https://example.com";
    }

    public PasswordEntry(string title, string username, string password, string url)
        : base(title, password)
    {
        Username = username;
        Url = url;
    }

    public PasswordEntry(PasswordEntry other) : base(other)
    {
        _username = other._username;
        _url = other._url;
    }

    public override string GetCategory() => "Пароль";

    public override string GetPrimaryTarget() => $"{_username} ({_url})";

    public override string Show(bool revealSecret = false)
    {
        string pass = revealSecret ? _secretValue : "••••••••";
        return $"[Пароль] {_title} | Логін: {_username} | URL: {_url} | Пароль: {pass} | Надійність: {StrengthScore}/100";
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