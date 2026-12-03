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
    private VaultFolder _rootVault = new("Головне сховище (Root)", "Архітектор безпеки", "Кореневий контейнер Zero-Knowledge");
    private VaultFolder _selectedFolder;

    private readonly VaultSecurityService _securityService = new();
    private readonly ICryptoProvider _cryptoProvider = new AesGcmCryptoProvider();
    private readonly IStorageProvider _fileStorage;
    private readonly IDataExporter[] _exporters = [new JsonDataExporter(), new XmlDataExporter()];

    // Узагальнені колекції (Лабораторна №7):
    // 1. Для вбудованого типу даних (історія згенерованих криптографічних солей/сесій)
    private readonly List<string> _sessionTelemetryTokens = [];
    // 2. Для користувацького типу даних (карантинний репозиторій вразливих записів)
    private readonly VaultRepository<VaultItem> _quarantineRepo = new("Карантин безпеки");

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
        _fileStorage = new LocalFileStorage(_cryptoProvider);
        _selectedFolder = _rootVault;
        InitializeUI();
        ConfigureDelegatesAndEvents();
        SeedHierarchicalData();
    }

    private void ConfigureDelegatesAndEvents()
    {
        LifecycleLogger.OnLogAdded += msg =>
        {
            if (_lstLifecycleLog.InvokeRequired)
                _lstLifecycleLog.Invoke(() => _lstLifecycleLog.Items.Insert(0, msg));
            else
                _lstLifecycleLog.Items.Insert(0, msg);
        };

        _securityService.TelemetryObservers += (severity, message) =>
        {
            _sessionTelemetryTokens.Add($"{DateTime.Now:HH:mm:ss}|{severity}|{Guid.NewGuid().ToString()[..6]}");
            LifecycleLogger.Log($"[Telemetry:{severity}] {message}");
        };

        _securityService.TelemetryObservers += (severity, _) =>
        {
            if (severity is "WARNING" or "ALERT")
            {
                _securityAlertsCount++;
                _lblSecurityStatus.Text = $"⚠️ Попереджень безпеки: {_securityAlertsCount}";
                _lblSecurityStatus.ForeColor = Color.Firebrick;
            }
        };

        _securityService.OnVaultStructureChanged += (_, _) =>
        {
            RebuildFolderTree();
            RefreshGrid();
        };

        _securityService.OnSecurityThreatDetected += (_, e) =>
            LifecycleLogger.Log($"[EVENT:SecurityThreat] Запис '{e.Node.Title}' -> {e.ActionName}");
    }

    private void SeedHierarchicalData()
    {
        var workFolder = new VaultFolder("Робота та DevOps", "TeamLead", "Корпоративні облікові записи");
        var cloudSubFolder = new VaultFolder("Хмарна інфраструктура", "DevOps Engineer", "AWS / Azure доступи");
        var personalFolder = new VaultFolder("Особисте та Фінанси", "Власник", "Приватні ключі та нотатки");

        cloudSubFolder.Insert(new PasswordEntry("AWS Root Console", "ops@company.ua", "Aws#9912_Secure!", "https://aws.amazon.com", DateTime.Today.AddDays(60)));
        cloudSubFolder.Insert(new SecureNoteEntry("AWS Root Recovery Codes", "8812-4410, 9921-0032, 7741-5519", "#aws #critical", true));

        var oldVpn = new PasswordEntry("Старий корпоративний VPN", "vpn_user", "12345", "https://vpn.company.ua", DateTime.Today.AddDays(-5));
        workFolder.Insert(new PasswordEntry("GitHub Enterprise", "architect@company.ua", "Tr0ub4dor&3_2026", "https://github.com", DateTime.Today.AddDays(45)));
        workFolder.Insert(oldVpn);
        workFolder.Insert(new LicenseKeyEntry("JetBrains Rider 2026", "JetBrains All Products", "JB26-9981-XKLP-4410", 3, DateTime.Today.AddMonths(8)));
        workFolder.Insert(cloudSubFolder);

        personalFolder.Insert(new PasswordEntry("Портал Дія.Бізнес", "fop_ivanenko", "Diia#Secure2026!", "https://business.diia.gov.ua", DateTime.Today.AddDays(120)));

        _rootVault.Insert(workFolder);
        _rootVault.Insert(personalFolder);

        _securityService.NotifyNodeAdded(oldVpn);
        RebuildFolderTree();
        RefreshGrid();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Лабораторна №7 (Generics, Колекції та Zero-Knowledge Файл)";
        Size = new Size(1200, 740);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        // Головне меню
        var menuStrip = new MenuStrip();

        var menuFile = new ToolStripMenuItem("Файл сховища (.zkv)");
        menuFile.DropDownItems.Add("💾 Зберегти зашифроване сховище (.zkv)...", null, (_, _) => SaveEncryptedVaultFile());
        menuFile.DropDownItems.Add("📂 Відкрити зашифроване сховище (.zkv)...", null, (_, _) => LoadEncryptedVaultFile());

        var menuGenerics = new ToolStripMenuItem("Generics та Колекції (Лаба 7)");
        menuGenerics.DropDownItems.Add("1. Колекція вбудованого типу List<string> (ітератор та заміна)", null, (_, _) => DemoBuiltInCollection());
        menuGenerics.DropDownItems.Add("2. VaultRepository<VaultItem>: перемістити вразливі в Карантин та відсортувати", null, (_, _) => DemoGenericRepositoryTransferAndSort());

        var menuTransfer = new ToolStripMenuItem("Експорт / Імпорт (JSON/XML)");
        foreach (var exporter in _exporters)
        {
            menuTransfer.DropDownItems.Add($"Експорт у {exporter.FormatName}...", null, (_, _) => RunExport(exporter));
            menuTransfer.DropDownItems.Add($"Імпорт з {exporter.FormatName}...", null, (_, _) => RunImport(exporter));
        }

        menuStrip.Items.AddRange([menuFile, menuGenerics, menuTransfer]);
        MainMenuStrip = menuStrip;

        // Ліва панель: Дерево груп
        var grpTree = new GroupBox { Text = "Ієрархія груп (Composite)", Location = new Point(15, 35), Size = new Size(290, 470) };
        _treeFolders = new TreeView { Location = new Point(10, 25), Size = new Size(270, 395), HideSelection = false };
        _treeFolders.AfterSelect += (_, e) =>
        {
            if (e.Node?.Tag is VaultFolder folder)
            {
                _selectedFolder = folder;
                RefreshGrid();
            }
        };

        var btnNewFolder = new Button { Text = "+ Підпапка", Location = new Point(10, 428), Width = 120, Height = 30 };
        btnNewFolder.Click += (_, _) => CreateSubFolder();

        var btnQuarantineDemo = new Button { Text = "Карантин <T>", Location = new Point(138, 428), Width = 142, Height = 30, BackColor = Color.FromArgb(254, 247, 224) };
        btnQuarantineDemo.Click += (_, _) => DemoGenericRepositoryTransferAndSort();

        grpTree.Controls.AddRange([_treeFolders, btnNewFolder, btnQuarantineDemo]);

        // Права верхня панель керування
        var pnlTop = new Panel { Location = new Point(315, 35), Size = new Size(855, 95), BorderStyle = BorderStyle.FixedSingle };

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
            Location = new Point(450, 11),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.SeaGreen
        };

        _chkRevealSecrets = new CheckBox { Text = "Показувати секрети", Location = new Point(695, 10), AutoSize = true };
        _chkRevealSecrets.CheckedChanged += (_, _) => { _revealSecrets = _chkRevealSecrets.Checked; RefreshGrid(); };

        var btnAdd = new Button { Text = "+ Додати", Location = new Point(12, 46), Width = 95, Height = 32, BackColor = Color.FromArgb(230, 244, 234) };
        btnAdd.Click += (_, _) => AddNewEntryToFolder();

        var btnDelete = new Button { Text = "Видалити", Location = new Point(113, 46), Width = 85, Height = 32, BackColor = Color.FromArgb(252, 232, 230) };
        btnDelete.Click += (_, _) => DeleteSelectedEntry();

        var btnSaveZkv = new Button { Text = "💾 Зберегти .zkv", Location = new Point(206, 46), Width = 125, Height = 32, BackColor = Color.FromArgb(232, 240, 254) };
        btnSaveZkv.Click += (_, _) => SaveEncryptedVaultFile();

        var btnLoadZkv = new Button { Text = "📂 Відкрити .zkv", Location = new Point(337, 46), Width = 125, Height = 32 };
        btnLoadZkv.Click += (_, _) => LoadEncryptedVaultFile();

        _cmbFormatterStrategy = new ComboBox { Location = new Point(472, 50), Width = 165, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbFormatterStrategy.Items.AddRange(["Повний вивід", "Аудит безпеки", "Компактний вигляд"]);
        _cmbFormatterStrategy.SelectedIndex = 0;
        _cmbFormatterStrategy.SelectedIndexChanged += (_, _) =>
        {
            _activeFormatter = _cmbFormatterStrategy.SelectedIndex switch
            {
                1 => VaultSecurityService.SecurityAuditFormat,
                2 => VaultSecurityService.CompactFormat,
                _ => VaultSecurityService.FullVerboseFormat
            };
            RefreshGrid();
        };

        _txtSearch = new TextBox { Location = new Point(645, 50), Width = 105, PlaceholderText = "Пошук..." };
        _txtSearch.TextChanged += (_, _) => RefreshGrid();

        _cmbCategoryFilter = new ComboBox { Location = new Point(756, 50), Width = 88, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbCategoryFilter.Items.AddRange(["Усі", "Пароль", "Ліцензія", "Нотатка"]);
        _cmbCategoryFilter.SelectedIndex = 0;
        _cmbCategoryFilter.SelectedIndexChanged += (_, _) => RefreshGrid();

        pnlTop.Controls.AddRange([_lblCurrentFolder, _lblSecurityStatus, _chkRevealSecrets, btnAdd, btnDelete, btnSaveZkv, btnLoadZkv, _cmbFormatterStrategy, _txtSearch, _cmbCategoryFilter]);

        // Таблиця
        _gridEntries = new DataGridView
        {
            Location = new Point(315, 140),
            Size = new Size(855, 365),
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
        _gridEntries.Columns.Add("FormattedView", "Подання запису");

        _gridEntries.Columns["Category"]!.FillWeight = 14;
        _gridEntries.Columns["Title"]!.FillWeight = 24;
        _gridEntries.Columns["FormattedView"]!.FillWeight = 62;

        var grpLog = new GroupBox { Text = "Журнал операцій, Generic-контейнерів та потокової криптографії", Location = new Point(15, 515), Size = new Size(1155, 165) };
        _lstLifecycleLog = new ListBox { Location = new Point(12, 22), Size = new Size(1130, 132), Font = new Font("Consolas", 9f) };
        grpLog.Controls.Add(_lstLifecycleLog);

        Controls.AddRange([menuStrip, grpTree, pnlTop, _gridEntries, grpLog]);
    }

    /// <summary>
    /// Zero-Knowledge серіалізація всього дерева сховища у бінарно-зашифрований потік на диску.
    /// </summary>
    private void SaveEncryptedVaultFile()
    {
        string masterPass = Microsoft.VisualBasic.Interaction.InputBox(
            "Введіть майстер-пароль для шифрування файлу сховища (AES-256-GCM):",
            "Zero-Knowledge Збереження",
            "MyMasterPass2026!");

        if (string.IsNullOrWhiteSpace(masterPass)) return;

        using var sfd = new SaveFileDialog
        {
            Filter = "Zero-Knowledge Vault (*.zkv)|*.zkv",
            FileName = "my_secure_vault.zkv"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _fileStorage.SaveVault(sfd.FileName, _rootVault, masterPass);
            MessageBox.Show("Сховище успішно зашифровано та збережено на диск!\nБез майстер-пароля дані неможливо прочитати.", "Збережено (.zkv)");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Помилка збереження: {ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Десеріалізація та розшифрування сховища з файлу .zkv за майстер-паролем.
    /// </summary>
    private void LoadEncryptedVaultFile()
    {
        using var ofd = new OpenFileDialog
        {
            Filter = "Zero-Knowledge Vault (*.zkv)|*.zkv"
        };

        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        string masterPass = Microsoft.VisualBasic.Interaction.InputBox(
            "Введіть майстер-пароль для розшифрування файлу:",
            "Zero-Knowledge Відкриття",
            "");

        if (string.IsNullOrWhiteSpace(masterPass)) return;

        try
        {
            VaultFolder loadedRoot = _fileStorage.LoadVault(ofd.FileName, masterPass);
            _rootVault = loadedRoot;
            _selectedFolder = _rootVault;
            RebuildFolderTree();
            RefreshGrid();
            MessageBox.Show("Сховище успішно розшифровано та завантажено!", "Успіх");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Відмова доступу (Zero-Knowledge)", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Програма №1 з методички ЛР №7: операції над колекцією вбудованого типу даних (List&lt;string&gt;).
    /// </summary>
    private void DemoBuiltInCollection()
    {
        // Додаємо кілька токенів, видаляємо застарілий, замінюємо елемент і проходимо через IEnumerator<string>
        _sessionTelemetryTokens.Add($"{DateTime.Now:HH:mm:ss}|MANUAL_CHECK|{RandomNumberGenerator.GetInt32(1000, 9999)}");
        if (_sessionTelemetryTokens.Count > 1)
        {
            _sessionTelemetryTokens.RemoveAt(0); // Видалення
            _sessionTelemetryTokens[0] += " [VERIFIED]"; // Заміна
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Колекція вбудованого типу List<string> (елементів: {_sessionTelemetryTokens.Count}):\n");

        // Обхід через явний ітератор IEnumerator<string>
        using IEnumerator<string> enumerator = _sessionTelemetryTokens.GetEnumerator();
        int idx = 1;
        while (enumerator.MoveNext())
        {
            sb.AppendLine($"{idx++}. {enumerator.Current}");
        }

        MessageBox.Show(sb.ToString(), "ЛР №7 (Частина 1): Колекція вбудованого типу + Ітератор");
    }

    /// <summary>
    /// Програма №2 з методички ЛР №7: узагальнений контейнер VaultRepository&lt;VaultItem&gt;,
    /// сортування за спаданням, пошук, переміщення у другий контейнер та сортування за зростанням.
    /// </summary>
    private void DemoGenericRepositoryTransferAndSort()
    {
        var primaryRepo = new VaultRepository<VaultItem>("Робочий пул");
        primaryRepo.AddRange(_selectedFolder.GetAllItemsRecursive());

        if (primaryRepo.Count == 0)
        {
            MessageBox.Show("У поточній папці немає записів для обробки.", "Інформація");
            return;
        }

        // 1. Сортування першого контейнера за спаданням
        primaryRepo.SortDescending();

        // 2. Пошук першого вразливого запису за предикатом (FindFirst)
        VaultItem? firstWeak = primaryRepo.FindFirst(item =>
            (item is IExpirable exp && exp.IsExpired()) ||
            (item is PasswordEntry pwd && pwd.StrengthScore < 70));

        // 3. Переміщення всіх вразливих/прострочених записів у другий контейнер (_quarantineRepo)
        _quarantineRepo.Clear();
        int moved = primaryRepo.TransferMatchingTo(_quarantineRepo, item =>
            (item is IExpirable exp && exp.IsExpired()) ||
            (item is PasswordEntry pwd && pwd.StrengthScore < 70));

        // 4. Сортування обох контейнерів за зростанням (використовує перевантажений оператор <)
        primaryRepo.SortAscending();
        _quarantineRepo.SortAscending();

        var report = new StringBuilder();
        report.AppendLine($"Перший знайдений вразливий запис: {firstWeak?.Title ?? "немає"}\n");
        report.AppendLine($"=== 1. Безпечні записи ({primaryRepo.Count}, відсортовані за зростанням) ===");
        foreach (var item in primaryRepo)
            report.AppendLine($" • [{item.GetCategory()}] {item.Title}");

        report.AppendLine($"\n=== 2. Карантинний контейнер ({_quarantineRepo.Count}, переміщено: {moved}) ===");
        foreach (var item in _quarantineRepo)
            report.AppendLine($" ⚠️ [{item.GetCategory()}] {item.Title}");

        MessageBox.Show(report.ToString(), "ЛР №7 (Частина 2): VaultRepository<T> та переміщення в Карантин");
    }

    private void CreateSubFolder()
    {
        string folderName = Microsoft.VisualBasic.Interaction.InputBox(
            $"Введіть назву нової підпапки всередині '{_selectedFolder.Title}':", "Нова група", "Новий проєкт");
        if (string.IsNullOrWhiteSpace(folderName)) return;

        var newFolder = new VaultFolder(folderName, "Користувач");
        _selectedFolder.Insert(newFolder);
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
    }

    private void RunImport(IDataExporter exporter)
    {
        using var ofd = new OpenFileDialog
        {
            Filter = $"{exporter.FormatName} файли (*.{exporter.FileExtension})|*.{exporter.FileExtension}"
        };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        foreach (var item in exporter.Import(File.ReadAllText(ofd.FileName, Encoding.UTF8)))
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
        if (cat != "Усі") items = items.Where(x => x.GetCategory() == cat);

        if (!string.IsNullOrWhiteSpace(_txtSearch.Text))
        {
            string q = _txtSearch.Text.Trim();
            items = items.Where(x => x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || x.GetPrimaryTarget().Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var item in items)
        {
            int idx = _gridEntries.Rows.Add(item.GetCategory(), item.Title, _activeFormatter(item, _revealSecrets));
            _gridEntries.Rows[idx].Tag = item;
            if (item is IExpirable exp && exp.IsExpired())
                _gridEntries.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255, 235, 238);
        }
    }
}