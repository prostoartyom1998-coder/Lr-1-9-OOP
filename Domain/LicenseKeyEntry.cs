using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.Domain;

public class LicenseKeyEntry : VaultItem, IExpirable, IValidatable
{
    private string _productName = string.Empty;
    private int _maxActivations;

    public string ProductName
    {
        get => _productName;
        set { _productName = value?.Trim() ?? string.Empty; _updatedAt = DateTime.Now; }
    }

    public int MaxActivations
    {
        get => _maxActivations;
        set
        {
            if (value < 1) throw new ArgumentException("Ê³ëüê³ñòü àêòèâàö³é ïîâèííà áóòè íå ìåíøå 1.");
            _maxActivations = value;
            _updatedAt = DateTime.Now;
        }
    }

    public DateTime? ExpiresAt { get; set; }

    public LicenseKeyEntry() : base()
    {
        _productName = "Software Product";
        _maxActivations = 1;
    }

    public LicenseKeyEntry(string title, string productName, string licenseKey, int maxActivations, DateTime? expiresAt = null)
        : base(title, licenseKey)
    {
        ProductName = productName;
        MaxActivations = maxActivations;
        ExpiresAt = expiresAt;
    }

    public LicenseKeyEntry(LicenseKeyEntry other) : base(other)
    {
        _productName = other._productName;
        _maxActivations = other._maxActivations;
        ExpiresAt = other.ExpiresAt;
    }

    public bool IsExpired() => ExpiresAt.HasValue && ExpiresAt.Value.Date < DateTime.Today;

    public int? GetDaysRemaining() =>
        ExpiresAt.HasValue ? (ExpiresAt.Value.Date - DateTime.Today).Days : null;

    public bool Validate(out string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(_productName))
        {
            errorMessage = "Âêàæ³òü íàçâó ïðîãðàìíîãî ïðîäóêòó.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(_secretValue))
        {
            errorMessage = "Ë³öåíç³éíèé êëþ÷ íå ìîæå áóòè ïîðîæí³ì.";
            return false;
        }
        errorMessage = string.Empty;
        return true;
    }

    public override string GetCategory() => "Ë³öåíç³ÿ";
    public override string GetPrimaryTarget() => $"{_productName} (ë³ì³ò: {_maxActivations} ÏÊ)";

    public override string Show(bool revealSecret = false)
    {
        string key = revealSecret ? _secretValue : "XXXX-XXXX-••••-••••";
        string expBadge = IsExpired() ? " [Ë²ÖÅÍÇ²ß ÇÀÊ²Í×ÈËÀÑß!]" : ExpiresAt.HasValue ? $" [Äî: {ExpiresAt:dd.MM.yyyy}]" : "";
        return $"[Ë³öåíç³ÿ] {_title} | Ïðîäóêò: {_productName} | Êëþ÷: {key}{expBadge}";
    }

    public override VaultItem Clone() => new LicenseKeyEntry(this);
}