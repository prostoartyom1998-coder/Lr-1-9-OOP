using System.Security.Cryptography;
using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Storage;

namespace ZeroKnowledgeVault.UI;

public partial class MainForm : Form
{
    private VaultContainer _vault = new();
    private SecureKey? _activeKey;
    private Func<VaultItem, string> _activeViewFormatter;

    private TextBox _txtTitle = null!;
    private TextBox _txtUsername = null!;
    private TextBox _txtSecret = null!;
    private TextBox _txtSearchTitle = null!;
    private TextBox _txtMasterPass = null!;
    private ListBox _lstVaultItems = null!;
    private ListBox _lstLifecycleLog = null!;
    private CheckBox _chkShowSecret = null!;
    private Label _lblVaultStatus = null!;

    public MainForm()
    {
        InitializeUI();

        LifecycleLogger.OnLogAdded += msg =>
        {
            if (_lstLifecycleLog.InvokeRequired)
                _lstLifecycleLog.Invoke(() => _lstLifecycleLog.Items.Insert(0, msg));
            else
                _lstLifecycleLog.Items.Insert(0, msg);
        };

        _activeViewFormatter = item => item.GetMaskedView();
        SeedInitialData();
    }

    private void SeedInitialData()
    {
        // Демонстрація роботи перевантаженого оператора +=
        _vault += new VaultItem("GitHub Enterprise", "architect@company.ua", "Tr0ub4dor&3_2026");
        _vault += new VaultItem("AWS Root Console", "ops@company.ua", "Aws#9912_Secure!");
        RefreshVaultList();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Лабораторна №2 (АТД та Перевантаження операцій)";
        Size = new Size(920, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        // 1. Блок майстер-ключа
        var grpKey = new GroupBox { Text = "1. Криптографічний ключ (SecureKey)", Location = new Point(15, 10), Size = new Size(875, 70) };
        grpKey.Controls.Add(new Label { Text = "Майстер-пароль:", Location = new Point(15, 28), AutoSize = true });
        _txtMasterPass = new TextBox { Text = "MySuperSecretMaster2026!", Location = new Point(135, 25), Width = 240, UseSystemPasswordChar = true };

        var btnCreateKey = new Button { Text = "Активувати ключ", Location = new Point(390, 23), Width = 140, Height = 28 };
        btnCreateKey.Click += (_, _) =>
        {
            _activeKey?.Dispose();
            _activeKey = new SecureKey(_txtMasterPass.Text, RandomNumberGenerator.GetBytes(16));
        };

        var btnDisposeKey = new Button { Text = "Знищити ключ (Dispose)", Location = new Point(540, 23), Width = 175, Height = 28 };
        btnDisposeKey.Click += (_, _) => _activeKey?.Dispose();

        grpKey.Controls.AddRange([_txtMasterPass, btnCreateKey, btnDisposeKey]);

        // 2. Блок операцій над АТД VaultContainer
        var grpOperations = new GroupBox { Text = "2. Операції над АТД VaultContainer (+=, -=, ==, <, >, індексатор [])", Location = new Point(15, 90), Size = new Size(875, 130) };

        grpOperations.Controls.Add(new Label { Text = "Назва:", Location = new Point(15, 30), AutoSize = true });
        _txtTitle = new TextBox { Text = "Azure Portal", Location = new Point(70, 27), Width = 175 };

        grpOperations.Controls.Add(new Label { Text = "Логін:", Location = new Point(260, 30), AutoSize = true });
        _txtUsername = new TextBox { Text = "admin@company.ua", Location = new Point(310, 27), Width = 185 };

        grpOperations.Controls.Add(new Label { Text = "Секрет:", Location = new Point(510, 30), AutoSize = true });
        _txtSecret = new TextBox { Text = "AzPass$2026", Location = new Point(570, 27), Width = 150 };

        var btnAddOp = new Button { Text = "Додати (vault += item)", Location = new Point(730, 25), Width = 130, Height = 30, BackColor = Color.FromArgb(230, 244, 234) };
        btnAddOp.Click += BtnAddOp_Click;

        var btnRemoveOp = new Button { Text = "Видалити обраний (vault -= item)", Location = new Point(15, 75), Width = 215, Height = 30, BackColor = Color.FromArgb(252, 232, 230) };
        btnRemoveOp.Click += BtnRemoveOp_Click;

        var btnCompareOp = new Button { Text = "Порівняти 1-й і 2-й (< та >)", Location = new Point(240, 75), Width = 200, Height = 30 };
        btnCompareOp.Click += BtnCompareOp_Click;

        grpOperations.Controls.Add(new Label { Text = "Пошук [title]:", Location = new Point(455, 81), AutoSize = true });
        _txtSearchTitle = new TextBox { Text = "GitHub Enterprise", Location = new Point(545, 78), Width = 175 };

        var btnIndexerSearch = new Button { Text = "Знайти vault[title]", Location = new Point(730, 75), Width = 130, Height = 30 };
        btnIndexerSearch.Click += BtnIndexerSearch_Click;

        grpOperations.Controls.AddRange([_txtTitle, _txtUsername, _txtSecret, btnAddOp, btnRemoveOp, btnCompareOp, _txtSearchTitle, btnIndexerSearch]);

        // 3. Вміст контейнера
        var grpVault = new GroupBox { Text = "3. Вміст сховища (VaultContainer)", Location = new Point(15, 230), Size = new Size(875, 200) };
        _lblVaultStatus = new Label { Text = "Статус: порожньо", Location = new Point(15, 25), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

        _chkShowSecret = new CheckBox { Text = "Делегат: показати відкриті секрети", Location = new Point(620, 23), AutoSize = true };
        _chkShowSecret.CheckedChanged += (_, _) =>
        {
            _activeViewFormatter = _chkShowSecret.Checked ? x => x.GetDetailedView() : x => x.GetMaskedView();
            RefreshVaultList();
        };

        _lstVaultItems = new ListBox { Location = new Point(15, 52), Size = new Size(845, 135), Font = new Font("Consolas", 9.5f) };
        grpVault.Controls.AddRange([_lblVaultStatus, _chkShowSecret, _lstVaultItems]);

        // 4. Журнал
        var grpLog = new GroupBox { Text = "4. Журнал операцій та життєвого циклу", Location = new Point(15, 440), Size = new Size(875, 185) };
        _lstLifecycleLog = new ListBox { Location = new Point(15, 25), Size = new Size(845, 148), Font = new Font("Consolas", 9f) };
        grpLog.Controls.Add(_lstLifecycleLog);

        Controls.AddRange([grpKey, grpOperations, grpVault, grpLog]);
    }

    private void BtnAddOp_Click(object? sender, EventArgs e)
    {
        try
        {
            var newItem = new VaultItem(_txtTitle.Text, _txtUsername.Text, _txtSecret.Text);
            // Використання перевантаженого оператора += (всередині перевіряє дублікати через ==)
            _vault += newItem;
            RefreshVaultList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Результат перевантаженого оператора", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnRemoveOp_Click(object? sender, EventArgs e)
    {
        int idx = _lstVaultItems.SelectedIndex;
        if (idx < 0)
        {
            MessageBox.Show("Оберіть запис у списку сховища для видалення.", "Підказка");
            return;
        }

        // Дістаємо об'єкт через перевантажений числовий індексатор vault[idx] і видаляємо через -=
        VaultItem target = _vault[idx];
        _vault -= target;
        RefreshVaultList();
    }

    private void BtnCompareOp_Click(object? sender, EventArgs e)
    {
        if (_vault.Count < 2)
        {
            MessageBox.Show("Для порівняння потрібно щонайменше 2 записи у сховищі.", "Інформація");
            return;
        }

        VaultItem first = _vault[0];
        VaultItem second = _vault[1];

        string comparison = first < second
            ? $"'{first.Title}' створено РАНІШЕ (<) ніж '{second.Title}'."
            : first > second
                ? $"'{first.Title}' створено ПІЗНІШЕ (>) ніж '{second.Title}'."
                : "Записи створені одночасно.";

        MessageBox.Show(comparison, "Перевантаження операторів < та >", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnIndexerSearch_Click(object? sender, EventArgs e)
    {
        // Використання перевантаженого рядкового індексатора vault["назва"]
        VaultItem? found = _vault[_txtSearchTitle.Text];
        if (found is null)
        {
            MessageBox.Show($"Запис '{_txtSearchTitle.Text}' не знайдено через індексатор vault[string].", "Пошук");
            return;
        }

        MessageBox.Show($"Знайдено через vault[\"{_txtSearchTitle.Text}\"]:\n{_activeViewFormatter(found)}", "Результат індексатора");
    }

    private void RefreshVaultList()
    {
        _lstVaultItems.Items.Clear();

        // Використання перевантаженого унарного оператора !
        if (!_vault)
        {
            _lblVaultStatus.Text = "Статус (!vault == true): Сховище порожнє (0 записів)";
            return;
        }

        _lblVaultStatus.Text = $"Статус (!vault == false): Активних записів — {_vault.Count}";
        for (int i = 0; i < _vault.Count; i++)
        {
            // Звернення через індексатор _vault[i]
            _lstVaultItems.Items.Add($"[{i}] {_activeViewFormatter(_vault[i])}");
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _activeKey?.Dispose();
        base.OnFormClosing(e);
    }
}