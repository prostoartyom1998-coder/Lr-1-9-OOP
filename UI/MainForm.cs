using System.Security.Cryptography;
using System.Text;
using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;
using ZeroKnowledgeVault.Serialization;
using ZeroKnowledgeVault.Storage;

namespace ZeroKnowledgeVault.UI;

public partial class MainForm : Form
{
    private  VaultContainer _vault = new();
    private readonly ICryptoProvider _cryptoProvider = new AesGcmCryptoProvider();
    private readonly IDataExporter[] _exporters = [new JsonDataExporter(), new XmlDataExporter()];

    private bool _revealSecrets;
    private DataGridView _gridEntries = null!;
    private TextBox _txtSearch = null!;
    private ComboBox _cmbCategoryFilter = null!;
    private ComboBox _cmbSortField = null!;
    private CheckBox _chkRevealSecrets = null!;
    private ListBox _lstLifecycleLog = null!;
    private Label _lblStats = null!;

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

        SeedPolymorphicData();
    }

    private void SeedPolymorphicData()
    {
        _vault += new PasswordEntry("GitHub Enterprise", "architect@company.ua", "Tr0ub4dor&3_2026", "https://github.com", DateTime.Today.AddDays(45));
        _vault += new PasswordEntry("Старий корпоративний VPN", "vpn_user", "OldPass123", "https://vpn.company.ua", DateTime.Today.AddDays(-5)); // Прострочений
        _vault += new LicenseKeyEntry("JetBrains Rider 2026", "JetBrains All Products", "JB26-9981-XKLP-4410", 3, DateTime.Today.AddMonths(8));
        _vault += new SecureNoteEntry("AWS Root Recovery Codes", "8812-4410, 9921-0032, 7741-5519", "#aws #critical", true);

        RefreshGrid();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Лабораторна №4 (Інтерфейси, AES-GCM, JSON/XML)";
        Size = new Size(1050, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        // Головне меню з інтерфейсним експортом/імпортом та криптографією
        var menuStrip = new MenuStrip();

        var menuVault = new ToolStripMenuItem("Сховище");
        menuVault.DropDownItems.Add("Додати новий запис...", null, (_, _) => AddNewEntry());
        menuVault.DropDownItems.Add("Редагувати обраний...", null, (_, _) => EditSelectedEntry());
        menuVault.DropDownItems.Add("Видалити обраний", null, (_, _) => DeleteSelectedEntry());
        menuVault.DropDownItems.Add(new ToolStripSeparator());
        menuVault.DropDownItems.Add("Перевірити прострочені (IExpirable)", null, (_, _) => ShowExpiredWarning());

        // Динамічна побудова меню експорту/імпорту через масив інтерфейсів IDataExporter[] (Open/Closed Principle)
        var menuTransfer = new ToolStripMenuItem("Експорт / Імпорт (IDataExporter)");
        foreach (var exporter in _exporters)
        {
            menuTransfer.DropDownItems.Add($"Експортувати у {exporter.FormatName}...", null, (_, _) => RunExport(exporter));
            menuTransfer.DropDownItems.Add($"Імпортувати з {exporter.FormatName}...", null, (_, _) => RunImport(exporter));
            menuTransfer.DropDownItems.Add(new ToolStripSeparator());
        }

        var menuCrypto = new ToolStripMenuItem("Криптографія (ICryptoProvider)");
        menuCrypto.DropDownItems.Add("Тест шифрування обраного запису (AES-256-GCM)", null, (_, _) => TestEncryptSelected());

        menuStrip.Items.AddRange([menuVault, menuTransfer, menuCrypto]);
        MainMenuStrip = menuStrip;

        // Панель керування
        var pnlTop = new Panel { Location = new Point(15, 35), Size = new Size(1005, 85), BorderStyle = BorderStyle.FixedSingle };

        var btnAdd = new Button { Text = "+ Додати запис", Location = new Point(12, 12), Width = 130, Height = 30, BackColor = Color.FromArgb(230, 244, 234) };
        btnAdd.Click += (_, _) => AddNewEntry();

        var btnEdit = new Button { Text = "Редагувати", Location = new Point(150, 12), Width = 105, Height = 30 };
        btnEdit.Click += (_, _) => EditSelectedEntry();

        var btnDelete = new Button { Text = "Видалити", Location = new Point(263, 12), Width = 95, Height = 30, BackColor = Color.FromArgb(252, 232, 230) };
        btnDelete.Click += (_, _) => DeleteSelectedEntry();

        var btnExportJson = new Button { Text = "Експорт JSON", Location = new Point(370, 12), Width = 115, Height = 30 };
        btnExportJson.Click += (_, _) => RunExport(_exporters[0]);

        var btnExportXml = new Button { Text = "Експорт XML", Location = new Point(492, 12), Width = 115, Height = 30 };
        btnExportXml.Click += (_, _) => RunExport(_exporters[1]);

        var btnTestAes = new Button { Text = "AES-256-GCM Тест", Location = new Point(615, 12), Width = 140, Height = 30, BackColor = Color.FromArgb(232, 240, 254) };
        btnTestAes.Click += (_, _) => TestEncryptSelected();

        _chkRevealSecrets = new CheckBox { Text = "Показувати секрети", Location = new Point(780, 16), AutoSize = true };
        _chkRevealSecrets.CheckedChanged += (_, _) => { _revealSecrets = _chkRevealSecrets.Checked; RefreshGrid(); };

        pnlTop.Controls.Add(new Label { Text = "Пошук:", Location = new Point(12, 53), AutoSize = true });
        _txtSearch = new TextBox { Location = new Point(68, 50), Width = 210 };
        _txtSearch.TextChanged += (_, _) => RefreshGrid();

        pnlTop.Controls.Add(new Label { Text = "Категорія:", Location = new Point(290, 53), AutoSize = true });
        _cmbCategoryFilter = new ComboBox { Location = new Point(365, 50), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbCategoryFilter.Items.AddRange(["Усі категорії", "Пароль", "Ліцензія", "Нотатка"]);
        _cmbCategoryFilter.SelectedIndex = 0;
        _cmbCategoryFilter.SelectedIndexChanged += (_, _) => RefreshGrid();

        pnlTop.Controls.Add(new Label { Text = "Сортування:", Location = new Point(530, 53), AutoSize = true });
        _cmbSortField = new ComboBox { Location = new Point(615, 50), Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbSortField.Items.AddRange(["За назвою (А -> Я)", "За назвою (Я -> А)", "За категорією", "За датою створення"]);
        _cmbSortField.SelectedIndex = 0;
        _cmbSortField.SelectedIndexChanged += (_, _) => ApplySorting();

        _lblStats = new Label { Text = "Записів: 0", Location = new Point(825, 53), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

        pnlTop.Controls.AddRange([btnAdd, btnEdit, btnDelete, btnExportJson, btnExportXml, btnTestAes, _chkRevealSecrets, _txtSearch, _cmbCategoryFilter, _cmbSortField, _lblStats]);

        // Таблиця записів
        _gridEntries = new DataGridView
        {
            Location = new Point(15, 130),
            Size = new Size(1005, 355),
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = Color.White
        };

        _gridEntries.Columns.Add("Category", "Категорія");
        _gridEntries.Columns.Add("Title", "Назва запису");
        _gridEntries.Columns.Add("Expiration", "Строк дії (IExpirable)");
        _gridEntries.Columns.Add("PolymorphicView", "Віртуальний вивід Show()");

        _gridEntries.Columns["Category"]!.FillWeight = 12;
        _gridEntries.Columns["Title"]!.FillWeight = 22;
        _gridEntries.Columns["Expiration"]!.FillWeight = 18;
        _gridEntries.Columns["PolymorphicView"]!.FillWeight = 48;

        var grpLog = new GroupBox { Text = "Журнал операцій, шифрування та серіалізації", Location = new Point(15, 495), Size = new Size(1005, 150) };
        _lstLifecycleLog = new ListBox { Location = new Point(12, 22), Size = new Size(980, 118), Font = new Font("Consolas", 9f) };
        grpLog.Controls.Add(_lstLifecycleLog);

        Controls.AddRange([menuStrip, pnlTop, _gridEntries, grpLog]);
    }

    private void RunExport(IDataExporter exporter)
    {
        using var sfd = new SaveFileDialog
        {
            Filter = $"{exporter.FormatName} файли (*.{exporter.FileExtension})|*.{exporter.FileExtension}",
            FileName = $"vault_export.{exporter.FileExtension}"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        string serialized = exporter.Export(_vault.GetAll());
        File.WriteAllText(sfd.FileName, serialized, Encoding.UTF8);
        LifecycleLogger.Log($"[IDataExporter:{exporter.FormatName}] Експортовано {_vault.Count} записів у '{Path.GetFileName(sfd.FileName)}'.");
        MessageBox.Show($"Успішно експортовано у формат {exporter.FormatName}!", "Експорт завершено");
    }

    private void RunImport(IDataExporter exporter)
    {
        using var ofd = new OpenFileDialog
        {
            Filter = $"{exporter.FormatName} файли (*.{exporter.FileExtension})|*.{exporter.FileExtension}"
        };

        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            string raw = File.ReadAllText(ofd.FileName, Encoding.UTF8);
            var imported = exporter.Import(raw);
            int added = 0;

            foreach (var item in imported)
            {
                try
                {
                    _vault += item;
                    added++;
                }
                catch { /* Пропускаємо дублікати при імпорті */ }
            }

            RefreshGrid();
            LifecycleLogger.Log($"[IDataExporter:{exporter.FormatName}] Імпортовано нових записів: {added}.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Помилка імпорту {exporter.FormatName}: {ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void TestEncryptSelected()
    {
        if (GetSelectedItem() is not VaultItem selected)
        {
            MessageBox.Show("Оберіть запис у таблиці для тестування шифрування.", "Підказка");
            return;
        }

        byte[] salt = RandomNumberGenerator.GetBytes(16);
        using var key = new SecureKey("MasterPassword2026!", salt);

        byte[] plainBytes = Encoding.UTF8.GetBytes(selected.Show(revealSecret: true));
        byte[] cipherBytes = _cryptoProvider.Encrypt(plainBytes, key);
        byte[] decryptedBytes = _cryptoProvider.Decrypt(cipherBytes, key);
        string restored = Encoding.UTF8.GetString(decryptedBytes);

        LifecycleLogger.Log($"[{_cryptoProvider.AlgorithmName}] Зашифровано '{selected.Title}' ({cipherBytes.Length} байт) та успішно розшифровано.");
        MessageBox.Show(
            $"Алгоритм: {_cryptoProvider.AlgorithmName}\n\n" +
            $"Base64 шифротекст (фрагмент):\n{Convert.ToBase64String(cipherBytes)[..Math.Min(64, Convert.ToBase64String(cipherBytes).Length)]}...\n\n" +
            $"Розшифрований текст:\n{restored}",
            "Zero-Knowledge Шифрування");
    }

    private void ShowExpiredWarning()
    {
        var expired = _vault.GetExpiredItems().ToList();
        if (expired.Count == 0)
        {
            MessageBox.Show("Прострочених паролів або ліцензій не виявлено.", "Перевірка IExpirable");
            return;
        }

        string list = string.Join("\n", expired.Select(x => $"• [{x.GetCategory()}] {x.Title}"));
        MessageBox.Show($"Увага! Виявлено прострочені записи ({expired.Count}):\n\n{list}", "Попередження IExpirable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void AddNewEntry()
    {
        using var dialog = new EntryEditorForm();
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.ResultItem != null)
        {
            try
            {
                _vault += dialog.ResultItem;
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка валідації (IValidatable)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void EditSelectedEntry()
    {
        if (GetSelectedItem() is not VaultItem selected) return;
        int actualIndex = _vault.GetAll().ToList().IndexOf(selected);
        using var dialog = new EntryEditorForm(selected);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.ResultItem != null)
        {
            try
            {
                _vault.ReplaceAt(actualIndex, dialog.ResultItem);
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка валідації", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void DeleteSelectedEntry()
    {
        if (GetSelectedItem() is not VaultItem selected) return;
        _vault -= selected;
        RefreshGrid();
    }

    private void ApplySorting()
    {
        switch (_cmbSortField.SelectedIndex)
        {
            case 0: _vault.SortByTitle(true); break;
            case 1: _vault.SortByTitle(false); break;
            case 2: _vault.SortByCategory(); break;
            case 3: _vault.SortByCreatedDate(true); break;
        }
        RefreshGrid();
    }

    private VaultItem? GetSelectedItem() =>
        _gridEntries.SelectedRows.Count > 0 ? _gridEntries.SelectedRows[0].Tag as VaultItem : null;

    private void RefreshGrid()
    {
        _gridEntries.Rows.Clear();
        var filtered = _vault.Search(_txtSearch.Text, _cmbCategoryFilter.SelectedItem?.ToString()).ToList();

        foreach (VaultItem item in filtered)
        {
            string expText = "Безстроково";
            bool isExpired = false;

            if (item is IExpirable exp && exp.ExpiresAt.HasValue)
            {
                isExpired = exp.IsExpired();
                expText = isExpired
                    ? $"ПРОСТРОЧЕНО ({exp.ExpiresAt:dd.MM.yyyy})"
                    : $"До {exp.ExpiresAt:dd.MM.yyyy} ({exp.GetDaysRemaining()} дн.)";
            }

            int rowIdx = _gridEntries.Rows.Add(
                item.GetCategory(),
                item.Title,
                expText,
                item.Show(_revealSecrets));

            _gridEntries.Rows[rowIdx].Tag = item;

            if (isExpired)
                _gridEntries.Rows[rowIdx].DefaultCellStyle.BackColor = Color.FromArgb(255, 235, 238);
        }

        _lblStats.Text = $"Показано: {filtered.Count} з {_vault.Count}";
    }
}