using System.Security.Cryptography;
using System.Text;
using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Crypto;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;
using ZeroKnowledgeVault.Serialization;

namespace ZeroKnowledgeVault.UI;

public partial class MainForm : Form
{
    private readonly VaultFolder _rootVault = new("Головне сховище (Root)", "Архітектор безпеки", "Кореневий контейнер Zero-Knowledge");
    private VaultFolder _selectedFolder;

    private readonly VaultSecurityService _securityService = new();
    private readonly ICryptoProvider _cryptoProvider = new AesGcmCryptoProvider();
    private readonly IDataExporter[] _exporters = [new JsonDataExporter(), new XmlDataExporter()];

    // Екземпляр делегата для динамічного вибору методу відображення під час виконання
    private VaultNodeFormatter _activeFormatter = VaultSecurityService.FullVerboseFormat;

    private bool _revealSecrets;
    private int _securityAlertsCount;

    private TreeView _treeFolders = null!;
    private DataGridView _gridEntries = null!;
    private TextBox _txtSearch = null!;
    private ComboBox _cmbCategoryFilter = null!;
    private ComboBox _cmbFormatterStrategy = null!;
    private CheckBox _chkRevealSecrets = null!;
    private ListBox _lstLifecycleLog = null!;
    private Label _lblCurrentFolder = null!;
    private Label _lblSecurityStatus = null!;

    public MainForm()
    {
        _selectedFolder = _rootVault;
        InitializeUI();
        ConfigureDelegatesAndEvents();
        SeedHierarchicalData();
    }

    /// <summary>
    /// Налаштування всіх 4 механізмів делегування та підписка на події (Лабораторна №6).
    /// </summary>
    private void ConfigureDelegatesAndEvents()
    {
        LifecycleLogger.OnLogAdded += msg =>
        {
            if (_lstLifecycleLog.InvokeRequired)
                _lstLifecycleLog.Invoke(() => _lstLifecycleLog.Items.Insert(0, msg));
            else
                _lstLifecycleLog.Items.Insert(0, msg);
        };

        // 1. Підписка кількох спостерігачів на Multicast-делегат TelemetryObservers
        _securityService.TelemetryObservers += (severity, message) =>
            LifecycleLogger.Log($"[Telemetry:{severity}] {message}");

        _securityService.TelemetryObservers += (severity, _) =>
        {
            if (severity is "WARNING" or "ALERT")
            {
                _securityAlertsCount++;
                _lblSecurityStatus.Text = $"⚠️ Попереджень безпеки: {_securityAlertsCount}";
                _lblSecurityStatus.ForeColor = Color.Firebrick;
            }
        };

        // 2. Підписка на подію OnVaultStructureChanged (автоматичне оновлення UI)
        _securityService.OnVaultStructureChanged += (_, e) =>
        {
            RebuildFolderTree();
            RefreshGrid();
        };

        // 3. Підписка на подію OnSecurityThreatDetected (реакція на загрозу безпеки)
        _securityService.OnSecurityThreatDetected += (_, e) =>
        {
            LifecycleLogger.Log($"[EVENT:SecurityThreat] Запис '{e.Node.Title}' -> {e.ActionName}");
        };
    }

    private void SeedHierarchicalData()
    {
        var workFolder = new VaultFolder("Робота та DevOps", "TeamLead", "Корпоративні облікові записи");
        var cloudSubFolder = new VaultFolder("Хмарна інфраструктура", "DevOps Engineer", "AWS / Azure доступи");
        var personalFolder = new VaultFolder("Особисте та Фінанси", "Власник", "Приватні ключі та нотатки");

        var awsPass = new PasswordEntry("AWS Root Console", "ops@company.ua", "Aws#9912_Secure!", "https://aws.amazon.com", DateTime.Today.AddDays(60));
        var awsNote = new SecureNoteEntry("AWS Root Recovery Codes", "8812-4410, 9921-0032, 7741-5519", "#aws #critical", true);
        cloudSubFolder.Insert(awsPass);
        cloudSubFolder.Insert(awsNote);

        var ghPass = new PasswordEntry("GitHub Enterprise", "architect@company.ua", "Tr0ub4dor&3_2026", "https://github.com", DateTime.Today.AddDays(45));
        var oldVpn = new PasswordEntry("Старий корпоративний VPN", "vpn_user", "12345", "https://vpn.company.ua", DateTime.Today.AddDays(-5));
        var riderLic = new LicenseKeyEntry("JetBrains Rider 2026", "JetBrains All Products", "JB26-9981-XKLP-4410", 3, DateTime.Today.AddMonths(8));

        workFolder.Insert(ghPass);
        workFolder.Insert(oldVpn);
        workFolder.Insert(riderLic);
        workFolder.Insert(cloudSubFolder);

        var diiaPass = new PasswordEntry("Портал Дія.Бізнес", "fop_ivanenko", "Diia#Secure2026!", "https://business.diia.gov.ua", DateTime.Today.AddDays(120));
        personalFolder.Insert(diiaPass);

        _rootVault.Insert(workFolder);
        _rootVault.Insert(personalFolder);

        // Сповіщаємо систему через події про початкове наповнення
        _securityService.NotifyNodeAdded(oldVpn);
        RebuildFolderTree();
        RefreshGrid();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Лабораторна №6 (Делегати та Події у C#)";
        Size = new Size(1180, 730);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        // Меню
        var menuStrip = new MenuStrip();
        var menuDelegates = new ToolStripMenuItem("Делегати та Події (Лаба 6)");
        menuDelegates.DropDownItems.Add("Запустити аудит групи з Callback-делегатом", null, (_, _) => RunAuditWithCallback());
        menuDelegates.DropDownItems.Add("Створити підпапку в обраній групі...", null, (_, _) => CreateSubFolder());

        var menuTransfer = new ToolStripMenuItem("Експорт / Імпорт");
        foreach (var exporter in _exporters)
        {
            menuTransfer.DropDownItems.Add($"Експорт у {exporter.FormatName}...", null, (_, _) => RunExport(exporter));
            menuTransfer.DropDownItems.Add($"Імпорт з {exporter.FormatName}...", null, (_, _) => RunImport(exporter));
        }

        menuStrip.Items.AddRange([menuDelegates, menuTransfer]);
        MainMenuStrip = menuStrip;

        // Ліва панель: Дерево груп
        var grpTree = new GroupBox { Text = "Ієрархія груп (Composite)", Location = new Point(15, 35), Size = new Size(290, 465) };
        _treeFolders = new TreeView { Location = new Point(10, 25), Size = new Size(270, 390), HideSelection = false };
        _treeFolders.AfterSelect += (_, e) =>
        {
            if (e.Node?.Tag is VaultFolder folder)
            {
                _selectedFolder = folder;
                RefreshGrid();
            }
        };

        var btnNewFolder = new Button { Text = "+ Підпапка", Location = new Point(10, 423), Width = 120, Height = 30 };
        btnNewFolder.Click += (_, _) => CreateSubFolder();

        var btnAuditCallback = new Button { Text = "Аудит (Callback)", Location = new Point(138, 423), Width = 142, Height = 30, BackColor = Color.FromArgb(232, 240, 254) };
        btnAuditCallback.Click += (_, _) => RunAuditWithCallback();

        grpTree.Controls.AddRange([_treeFolders, btnNewFolder, btnAuditCallback]);

        // Права верхня панель керування
        var pnlTop = new Panel { Location = new Point(315, 35), Size = new Size(835, 95), BorderStyle = BorderStyle.FixedSingle };

        _lblCurrentFolder = new Label
        {
            Text = "Група: Головне сховище",
            Location = new Point(12, 10),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 65, 130)
        };

        _lblSecurityStatus = new Label
        {
            Text = "🛡️ Статус безпеки: норма",
            Location = new Point(440, 11),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.SeaGreen
        };

        _chkRevealSecrets = new CheckBox { Text = "Показувати секрети", Location = new Point(675, 10), AutoSize = true };
        _chkRevealSecrets.CheckedChanged += (_, _) => { _revealSecrets = _chkRevealSecrets.Checked; RefreshGrid(); };

        var btnAdd = new Button { Text = "+ Додати запис", Location = new Point(12, 46), Width = 130, Height = 32, BackColor = Color.FromArgb(230, 244, 234) };
        btnAdd.Click += (_, _) => AddNewEntryToFolder();

        var btnDelete = new Button { Text = "Видалити", Location = new Point(150, 46), Width = 95, Height = 32, BackColor = Color.FromArgb(252, 232, 230) };
        btnDelete.Click += (_, _) => DeleteSelectedEntry();

        // Вибір методу делегата VaultNodeFormatter під час виконання (Спосіб №1 з методички)
        pnlTop.Controls.Add(new Label { Text = "Делегат формату:", Location = new Point(255, 53), AutoSize = true });
        _cmbFormatterStrategy = new ComboBox { Location = new Point(370, 50), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbFormatterStrategy.Items.AddRange([
            "Повний вивід (FullVerbose)",
            "Аудит безпеки (SecurityAudit)",
            "Компактний вигляд (Compact)"
        ]);
        _cmbFormatterStrategy.SelectedIndex = 0;
        _cmbFormatterStrategy.SelectedIndexChanged += (_, _) =>
        {
            // Динамічно змінюємо цільовий метод у делегаті _activeFormatter
            _activeFormatter = _cmbFormatterStrategy.SelectedIndex switch
            {
                1 => VaultSecurityService.SecurityAuditFormat,
                2 => VaultSecurityService.CompactFormat,
                _ => VaultSecurityService.FullVerboseFormat
            };
            LifecycleLogger.Log($"[Delegate Strategy] Змінено метод форматування на '{_cmbFormatterStrategy.SelectedItem}'.");
            RefreshGrid();
        };

        _txtSearch = new TextBox { Location = new Point(580, 50), Width = 125, PlaceholderText = "Пошук..." };
        _txtSearch.TextChanged += (_, _) => RefreshGrid();

        _cmbCategoryFilter = new ComboBox { Location = new Point(712, 50), Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbCategoryFilter.Items.AddRange(["Усі", "Пароль", "Ліцензія", "Нотатка"]);
        _cmbCategoryFilter.SelectedIndex = 0;
        _cmbCategoryFilter.SelectedIndexChanged += (_, _) => RefreshGrid();

        pnlTop.Controls.AddRange([_lblCurrentFolder, _lblSecurityStatus, _chkRevealSecrets, btnAdd, btnDelete, _cmbFormatterStrategy, _txtSearch, _cmbCategoryFilter]);

        // Таблиця елементів
        _gridEntries = new DataGridView
        {
            Location = new Point(315, 140),
            Size = new Size(835, 360),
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
        _gridEntries.Columns.Add("FormattedView", "Подання через делегат VaultNodeFormatter");

        _gridEntries.Columns["Category"]!.FillWeight = 14;
        _gridEntries.Columns["Title"]!.FillWeight = 24;
        _gridEntries.Columns["FormattedView"]!.FillWeight = 62;

        // Журнал подій та делегатів
        var grpLog = new GroupBox { Text = "Журнал подій (Events), телеметрії (Observer) та викликів делегатів", Location = new Point(15, 510), Size = new Size(1135, 165) };
        _lstLifecycleLog = new ListBox { Location = new Point(12, 22), Size = new Size(1110, 132), Font = new Font("Consolas", 9f) };
        grpLog.Controls.Add(_lstLifecycleLog);

        Controls.AddRange([menuStrip, grpTree, pnlTop, _gridEntries, grpLog]);
    }

    /// <summary>
    /// Демонстрація виклику методу з передачею Callback-делегата (Спосіб №3 з методички).
    /// </summary>
    private void RunAuditWithCallback()
    {
        _securityAlertsCount = 0;
        _lblSecurityStatus.Text = "🛡️ Статус безпеки: перевірка...";
        _lblSecurityStatus.ForeColor = Color.SeaGreen;

        _securityService.RunTreeAudit(_selectedFolder, (totalChecked, issuesFound, elapsed) =>
        {
            // Цей блок виконається як Callback після завершення обходу дерева
            string summary = $"Аудит групи '{_selectedFolder.Title}' завершено за {elapsed.TotalMilliseconds:F2} мс!\n\n" +
                             $"Перевірено об'єктів: {totalChecked}\n" +
                             $"Виявлено проблем безпеки: {issuesFound}";
            MessageBox.Show(summary, "Зворотний виклик (AuditCompletedCallback)",
                MessageBoxButtons.OK, issuesFound > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        });
    }

    private void CreateSubFolder()
    {
        string folderName = Microsoft.VisualBasic.Interaction.InputBox(
            $"Введіть назву нової підпапки всередині '{_selectedFolder.Title}':",
            "Нова група",
            "Новий проєкт");

        if (string.IsNullOrWhiteSpace(folderName)) return;

        var newFolder = new VaultFolder(folderName, "Користувач");
        _selectedFolder.Insert(newFolder);
        // Генеруємо подію зміни структури — UI оновиться автоматично в обробнику події
        _securityService.NotifyNodeAdded(newFolder);
    }

    private void AddNewEntryToFolder()
    {
        using var dialog = new EntryEditorForm();
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.ResultItem != null)
        {
            if (dialog.ResultItem is IValidatable validatable && !validatable.Validate(out string error))
            {
                MessageBox.Show(error, "Помилка валідації", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _selectedFolder.Insert(dialog.ResultItem);
            // Подія автоматично оновить дерево, таблицю та перевірить пароль на надійність
            _securityService.NotifyNodeAdded(dialog.ResultItem);
        }
    }

    private void DeleteSelectedEntry()
    {
        if (_gridEntries.SelectedRows.Count == 0 || _gridEntries.SelectedRows[0].Tag is not VaultItem selected) return;
        _selectedFolder.Remove(selected);
        _securityService.NotifyNodeRemoved(selected);
    }

    private void RunExport(IDataExporter exporter)
    {
        using var sfd = new SaveFileDialog
        {
            Filter = $"{exporter.FormatName} файли (*.{exporter.FileExtension})|*.{exporter.FileExtension}",
            FileName = $"{_selectedFolder.Title}_export.{exporter.FileExtension}"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        File.WriteAllText(sfd.FileName, exporter.Export(_selectedFolder.GetAllItemsRecursive()), Encoding.UTF8);
        _securityService.TelemetryObservers?.Invoke("EXPORT", $"Експортовано у {exporter.FormatName}: {Path.GetFileName(sfd.FileName)}");
    }

    private void RunImport(IDataExporter exporter)
    {
        using var ofd = new OpenFileDialog
        {
            Filter = $"{exporter.FormatName} файли (*.{exporter.FileExtension})|*.{exporter.FileExtension}"
        };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        var imported = exporter.Import(File.ReadAllText(ofd.FileName, Encoding.UTF8)).ToList();
        foreach (var item in imported)
        {
            _selectedFolder.Insert(item);
            _securityService.NotifyNodeAdded(item);
        }
    }

    private void RebuildFolderTree()
    {
        _treeFolders.Nodes.Clear();
        _treeFolders.Nodes.Add(BuildTreeNode(_rootVault));
        _treeFolders.ExpandAll();
    }

    private static TreeNode BuildTreeNode(VaultFolder folder)
    {
        var node = new TreeNode($"📁 {folder.Title} ({folder.GetTotalItemsCount()})") { Tag = folder };
        foreach (var subFolder in folder.Children.OfType<VaultFolder>())
            node.Nodes.Add(BuildTreeNode(subFolder));
        return node;
    }

    private void RefreshGrid()
    {
        _lblCurrentFolder.Text = $"Група: {_selectedFolder.Title} | Власник: {_selectedFolder.Owner}";
        _gridEntries.Rows.Clear();

        IEnumerable<VaultItem> items = _selectedFolder.GetAllItemsRecursive();

        string cat = _cmbCategoryFilter.SelectedItem?.ToString() ?? "Усі";
        if (cat != "Усі")
            items = items.Where(x => x.GetCategory() == cat);

        if (!string.IsNullOrWhiteSpace(_txtSearch.Text))
        {
            string q = _txtSearch.Text.Trim();
            items = items.Where(x => x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || x.GetPrimaryTarget().Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var item in items)
        {
            // Виклик активного делегата форматування _activeFormatter
            string formattedText = _activeFormatter(item, _revealSecrets);
            int idx = _gridEntries.Rows.Add(item.GetCategory(), item.Title, formattedText);
            _gridEntries.Rows[idx].Tag = item;

            if (item is IExpirable exp && exp.IsExpired())
                _gridEntries.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255, 235, 238);
        }
    }
}