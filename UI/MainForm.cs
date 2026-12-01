using System.Security.Cryptography;
using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;
using ZeroKnowledgeVault.Domain;

namespace ZeroKnowledgeVault.UI;

public partial class MainForm : Form
{
    private VaultItem? _currentItem;
    private SecureKey? _activeKey;

    // Делегат — ідіоматичний аналог покажчика на компонент-функцію з методички
    private Func<VaultItem, string> _activeViewFormatter;

    private TextBox _txtTitle = null!;
    private TextBox _txtUsername = null!;
    private TextBox _txtSecret = null!;
    private TextBox _txtMasterPass = null!;
    private Label _lblItemPreview = null!;
    private ListBox _lstLifecycleLog = null!;
    private CheckBox _chkShowSecret = null!;

    public MainForm()
    {
        InitializeUI();

        // Підписуємось на лог життєвого циклу об'єктів
        LifecycleLogger.OnLogAdded += msg =>
        {
            if (_lstLifecycleLog.InvokeRequired)
                _lstLifecycleLog.Invoke(() => _lstLifecycleLog.Items.Add(msg));
            else
                _lstLifecycleLog.Items.Add(msg);
        };

        // За замовчуванням вказівник-делегат спрямований на маскований перегляд
        _activeViewFormatter = item => item.GetMaskedView();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Лабораторна №1";
        Size = new Size(880, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        var grpKey = new GroupBox { Text = "1. Криптографічний ключ (SecureKey + IDisposable)", Location = new Point(15, 15), Size = new Size(830, 85) };
        var lblPass = new Label { Text = "Майстер-пароль:", Location = new Point(15, 35), AutoSize = true };
        _txtMasterPass = new TextBox { Text = "MySuperSecretMaster2026!", Location = new Point(135, 32), Width = 220, UseSystemPasswordChar = true };

        var btnCreateKey = new Button { Text = "Створити ключ", Location = new Point(370, 30), Width = 135, Height = 30 };
        btnCreateKey.Click += BtnCreateKey_Click;

        var btnDisposeKey = new Button { Text = "Знищити ключ (Dispose)", Location = new Point(515, 30), Width = 175, Height = 30 };
        btnDisposeKey.Click += BtnDisposeKey_Click;

        var btnForceGc = new Button { Text = "Викликати GC", Location = new Point(700, 30), Width = 115, Height = 30 };
        btnForceGc.Click += (_, _) =>
        {
            _activeKey = null; // Втрачаємо посилання без Dispose, щоб продемонструвати фіналізатор ~SecureKey()
            GC.Collect();
            GC.WaitForPendingFinalizers();
        };

        grpKey.Controls.AddRange([lblPass, _txtMasterPass, btnCreateKey, btnDisposeKey, btnForceGc]);

        var grpItem = new GroupBox { Text = "2. Запис сховища (VaultItem — 3 конструктори та Делегат перегляду)", Location = new Point(15, 110), Size = new Size(830, 195) };

        grpItem.Controls.Add(new Label { Text = "Назва:", Location = new Point(15, 32), AutoSize = true });
        _txtTitle = new TextBox { Text = "GitHub Enterprise", Location = new Point(90, 29), Width = 200 };

        grpItem.Controls.Add(new Label { Text = "Логін:", Location = new Point(310, 32), AutoSize = true });
        _txtUsername = new TextBox { Text = "architect@company.ua", Location = new Point(365, 29), Width = 200 };

        grpItem.Controls.Add(new Label { Text = "Пароль:", Location = new Point(580, 32), AutoSize = true });
        _txtSecret = new TextBox { Text = "Tr0ub4dor&3_2026", Location = new Point(645, 29), Width = 165 };

        var btnDefaultCtor = new Button { Text = "Конструктор без параметрів", Location = new Point(15, 72), Width = 200, Height = 32 };
        btnDefaultCtor.Click += (_, _) =>
        {
            _currentItem = new VaultItem();
            RefreshPreview();
        };

        var btnParamCtor = new Button { Text = "Конструктор з параметрами", Location = new Point(225, 72), Width = 200, Height = 32 };
        btnParamCtor.Click += (_, _) =>
        {
            try
            {
                _currentItem = new VaultItem(_txtTitle.Text, _txtUsername.Text, _txtSecret.Text);
                RefreshPreview();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка валідації", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        var btnCopyCtor = new Button { Text = "Конструктор копіювання", Location = new Point(435, 72), Width = 190, Height = 32 };
        btnCopyCtor.Click += (_, _) =>
        {
            if (_currentItem == null)
            {
                MessageBox.Show("Спочатку створіть базовий об'єкт!", "Інформація", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _currentItem = new VaultItem(_currentItem);
            RefreshPreview();
        };

        _chkShowSecret = new CheckBox { Text = "Делегат: показати секрет", Location = new Point(640, 77), AutoSize = true };
        _chkShowSecret.CheckedChanged += (_, _) =>
        {
            // Перемикаємо метод, на який вказує делегат
            _activeViewFormatter = _chkShowSecret.Checked
                ? item => item.GetDetailedView()
                : item => item.GetMaskedView();
            RefreshPreview();
        };

        _lblItemPreview = new Label
        {
            Text = "Поточний об'єкт: [не створено]",
            Location = new Point(15, 120),
            Size = new Size(795, 55),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(245, 247, 250),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0)
        };

        grpItem.Controls.AddRange([btnDefaultCtor, btnParamCtor, btnCopyCtor, _chkShowSecret, _lblItemPreview]);

        var grpLog = new GroupBox { Text = "3. Журнал життєвого циклу об'єктів (Конструктори / Dispose / Фіналізатор)", Location = new Point(15, 315), Size = new Size(830, 245) };
        _lstLifecycleLog = new ListBox { Location = new Point(15, 25), Size = new Size(800, 205), Font = new Font("Consolas", 9f) };
        grpLog.Controls.Add(_lstLifecycleLog);

        Controls.AddRange([grpKey, grpItem, grpLog]);
    }

    private void BtnCreateKey_Click(object? sender, EventArgs e)
    {
        _activeKey?.Dispose();
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        _activeKey = new SecureKey(_txtMasterPass.Text, salt);
    }

    private void BtnDisposeKey_Click(object? sender, EventArgs e)
    {
        if (_activeKey == null || _activeKey.IsDisposed)
        {
            MessageBox.Show("Активний ключ відсутній або вже знищений.", "Інформація");
            return;
        }
        _activeKey.Dispose();
    }

    private void RefreshPreview()
    {
        if (_currentItem == null) return;
        // Виклик методу через делегат
        _lblItemPreview.Text = _activeViewFormatter(_currentItem);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _activeKey?.Dispose();
        base.OnFormClosing(e);
    }
}