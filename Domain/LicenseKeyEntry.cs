namespace ZeroKnowledgeVault.Domain;

/// <summary>
/// Спеціалізований запис: ліцензійний ключ програмного забезпечення.
/// </summary>
public class LicenseKeyEntry : VaultItem
{
    private string _productName = string.Empty;
    private int _maxActivations;

    public string ProductName
    {
        get => _productName;
        set
        {
            _productName = value?.Trim() ?? string.Empty;
            _updatedAt = DateTime.Now;
        }
    }

    public int MaxActivations
    {
        get => _maxActivations;
        set
        {
            if (value < 1)
                throw new ArgumentException("Кількість активацій повинна бути не менше 1.");
            _maxActivations = value;
            _updatedAt = DateTime.Now;
        }
    }

    public LicenseKeyEntry() : base()
    {
        _productName = "Software Product";
        _maxActivations = 1;
    }

    public LicenseKeyEntry(string title, string productName, string licenseKey, int maxActivations)
        : base(title, licenseKey)
    {
        ProductName = productName;
        MaxActivations = maxActivations;
    }

    public LicenseKeyEntry(LicenseKeyEntry other) : base(other)
    {
        _productName = other._productName;
        _maxActivations = other._maxActivations;
    }

    public override string GetCategory() => "Ліцензія";

    public override string GetPrimaryTarget() => $"{_productName} (ліміт: {_maxActivations} ПК)";

    public override string Show(bool revealSecret = false)
    {
        string key = revealSecret ? _secretValue : "XXXX-XXXX-••••-••••";
        return $"[Ліцензія] {_title} | Продукт: {_productName} | Активацій: {_maxActivations} | Ключ: {key}";
    }

    public override VaultItem Clone() => new LicenseKeyEntry(this);
}