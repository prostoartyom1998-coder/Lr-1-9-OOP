// Псевдоніми типів (вимога ЛР №8)
using VaultTree = ZeroKnowledgeVault.Domain.VaultFolder;
using CryptoKey = ZeroKnowledgeVault.Crypto.SecureKey;

using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Attributes;
using ZeroKnowledgeVault.Crypto;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;
using ZeroKnowledgeVault.Exceptions;
using ZeroKnowledgeVault.Extensions;
using ZeroKnowledgeVault.Serialization;
using ZeroKnowledgeVault.Storage;

namespace ZeroKnowledgeVault.UI;

public partial class MainForm : Form
{
    private VaultTree _rootVault = new("Головне сховище (Root)", "Архітектор безпеки", "Кореневий контейнер Zero-Knowledge");
    private VaultTree _selectedFolder;

    private readonly VaultSecurityService _securityService = new();
    private readonly ICryptoProvider _cryptoProvider = new AesGcmCryptoProvider();
    private readonly IStorageProvider _fileStorage;
    private readonly IDataExporter[] _exporters = [new JsonDataExporter(), new XmlDataExporter()];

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

    // Оголошення часткового методу (partial method), реалізованого в MainForm.FileOperations.cs
    partial void OnAfterVaultLoaded();

    public MainForm()
    {
        _fileStorage = new LocalFileStorage(_cryptoProvider);
        _selectedFolder = _rootVault;
        InitializeUI();
        ConfigureDelegatesAndEvents();
        SeedHierarchicalData();
    }

    /// <summary>
    /// Централізований обробник винятків для всіх операцій користувача.
    /// </summary>
    protected void ExecuteSafely(Action action)
    {
        try
        {
            action();
        }
        catch (VaultAuthenticationException authEx)
        {
            LifecycleLogger.Log($"[SECURITY BLOCK:{authEx.ErrorCode}] {authEx.Message}");
            MessageBox.Show(authEx.Message, "Помилка автентифікації Zero-Knowledge", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (VaultValidationException valEx)
        {
            LifecycleLogger.Log($"[VALIDATION:{valEx.ErrorCode}] {valEx.Message}");
            MessageBox.Show(valEx.Message, "Помилка валідації даних", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (VaultException vEx)
        {
            LifecycleLogger.Log($"[VAULT ERROR:{vEx.ErrorCode}] {vEx.Message}");
            MessageBox.Show(vEx.Message, "Помилка сховища", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            LifecycleLogger.Log($"[UNEXPECTED ERROR] {ex.Message}");
            MessageBox.Show($"Непередбачена помилка: {ex.Message}", "Системна помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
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
        var workFolder = new VaultTree("Робота та DevOps", "TeamLead", "Корпоративні облікові записи");
        var personalFolder = new VaultTree("Особисте та Фінанси", "Власник", "Приватні ключі та нотатки");

        workFolder.Insert(new PasswordEntry("GitHub Enterprise", "architect@company.ua", "Tr0ub4dor&3_2026", "https://github.com", DateTime.Today.AddDays(45)));
        workFolder.Insert(new LicenseKeyEntry("JetBrains Rider 2026", "JetBrains All Products", "JB26-9981-XKLP-4410", 3, DateTime.Today.AddMonths(8)));
        personalFolder.Insert(new PasswordEntry("Портал Дія.Бізнес", "fop_ivanenko", "Diia#Secure2026!", "https://business.diia.gov.ua", DateTime.Today.AddDays(120)));

        _rootVault.Insert(workFolder);
        _rootVault.Insert(personalFolder);

        RebuildFolderTree();
        RefreshGrid();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Фінальний проєкт (ЛР №1–8: DLL, Винятки, Атрибути, Extensions, Partial)";
        Size = new Size(1280, 800);
        MinimumSize = new Size(1050, 680);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized; // Відкривати одразу на весь екран
        Font = new Font("Segoe UI", 9.5f);

        // 1. Головне меню
        var menuStrip = new MenuStrip();

        var menuFile = new ToolStripMenuItem("Файл (.zkv)");
        menuFile.DropDownItems.Add("💾 Зберегти зашифроване сховище (.zkv)...", null, (_, _) => ExecuteSafely(SaveEncryptedVaultFile));
        menuFile.DropDownItems.Add("📂 Відкрити зашифроване сховище (.zkv)...", null, (_, _) => ExecuteSafely(LoadEncryptedVaultFile));

        var menuLab8 = new ToolStripMenuItem("Архітектура C# (Лаба 8)");
        menuLab8.DropDownItems.Add("1. Метод розширення: звіт ентропії групи (BuildSecuritySummary)", null, (_, _) =>
            MessageBox.Show(_selectedFolder.BuildSecuritySummary(), "Extension Method: VaultFolder.BuildSecuritySummary()"));
        menuLab8.DropDownItems.Add("2. Атрибути [SensitiveData]: інспекція класу CryptoKey", null, (_, _) =>
            MessageBox.Show(SecurityMetadataInspector.InspectType(typeof(CryptoKey)), "Reflection + Custom Attribute"));
        menuLab8.DropDownItems.Add("3. Тест власного винятку VaultValidationException", null, (_, _) =>
            ExecuteSafely(() => throw new VaultValidationException("Демонстрація перехоплення спеціалізованого винятку сховища!")));

        menuStrip.Items.AddRange([menuFile, menuLab8]);
        MainMenuStrip = menuStrip;

        // 2. Головний адаптивний сітковий контейнер (верх: робоча область, низ: журнал)
        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(10)
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 74f)); // 74% висоти — дерево та таблиця
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 26f)); // 26% висоти — журнал подій

        // 3. Розділювач лівої панелі (Дерево) та правої панелі (Керування + Таблиця)
        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 310,
            FixedPanel = FixedPanel.Panel1
        };

        // --- ЛІВА ПАНЕЛЬ: Ієрархія груп ---
        var grpTree = new GroupBox
        {
            Text = "Ієрархія груп (ZeroKnowledgeVault.Core.dll)",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        var treeLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };
        treeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        treeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        treeLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        treeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));

        _treeFolders = new TreeView
        {
            Dock = DockStyle.Fill,
            HideSelection = false
        };
        _treeFolders.AfterSelect += (_, e) =>
        {
            if (e.Node?.Tag is VaultTree folder)
            {
                _selectedFolder = folder;
                RefreshGrid();
            }
        };
        treeLayout.Controls.Add(_treeFolders, 0, 0);
        treeLayout.SetColumnSpan(_treeFolders, 2);

        var btnNewFolder = new Button { Text = "+ Підпапка", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 3, 0) };
        btnNewFolder.Click += (_, _) => ExecuteSafely(CreateSubFolder);

        var btnSummary = new Button { Text = "Ентропія (Ext)", Dock = DockStyle.Fill, Margin = new Padding(3, 4, 0, 0), BackColor = Color.FromArgb(232, 240, 254) };
        btnSummary.Click += (_, _) => MessageBox.Show(_selectedFolder.BuildSecuritySummary(), "Extension Method");

        treeLayout.Controls.Add(btnNewFolder, 0, 1);
        treeLayout.Controls.Add(btnSummary, 1, 1);
        grpTree.Controls.Add(treeLayout);
        splitContainer.Panel1.Controls.Add(grpTree);

        // --- ПРАВА ПАНЕЛЬ: Верхня панель інструментів + Таблиця записів ---
        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92f));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var pnlTop = new Panel
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(10)
        };

        // Верхній рядок статусів (рознесено по краях, щоб текст не накладався!)
        _lblCurrentFolder = new Label
        {
            Text = "Група: Головне сховище",
            Location = new Point(12, 10),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 65, 130)
        };

        _chkRevealSecrets = new CheckBox
        {
            Text = "Показувати секрети",
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(pnlTop.Width - 175, 10)
        };
        _chkRevealSecrets.CheckedChanged += (_, _) => { _revealSecrets = _chkRevealSecrets.Checked; RefreshGrid(); };

        _lblSecurityStatus = new Label
        {
            Text = "🛡️ норма",
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(pnlTop.Width - 440 , 11),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.SeaGreen
        };

        // Нижній рядок кнопок та фільтрів
        var btnAdd = new Button { Text = "+ Додати", Location = new Point(12, 46), Width = 105, Height = 32, BackColor = Color.FromArgb(230, 244, 234) };
        btnAdd.Click += (_, _) => ExecuteSafely(AddNewEntryToFolder);

        var btnDelete = new Button { Text = "Видалити", Location = new Point(125, 46), Width = 95, Height = 32, BackColor = Color.FromArgb(252, 232, 230) };
        btnDelete.Click += (_, _) => ExecuteSafely(DeleteSelectedEntry);

        var btnSaveZkv = new Button { Text = "💾 Зберегти .zkv", Location = new Point(228, 46), Width = 135, Height = 32, BackColor = Color.FromArgb(232, 240, 254) };
        btnSaveZkv.Click += (_, _) => ExecuteSafely(SaveEncryptedVaultFile);

        var btnLoadZkv = new Button { Text = "📂 Відкрити .zkv", Location = new Point(371, 46), Width = 135, Height = 32 };
        btnLoadZkv.Click += (_, _) => ExecuteSafely(LoadEncryptedVaultFile);

        _cmbFormatterStrategy = new ComboBox { Location = new Point(518, 50), Width = 175, DropDownStyle = ComboBoxStyle.DropDownList };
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

        _txtSearch = new TextBox { Location = new Point(703, 50), Width = 160, PlaceholderText = "Пошук..." };
        _txtSearch.TextChanged += (_, _) => RefreshGrid();

        _cmbCategoryFilter = new ComboBox { Location = new Point(871, 50), Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbCategoryFilter.Items.AddRange(["Усі", "Пароль", "Ліцензія", "Нотатка"]);
        _cmbCategoryFilter.SelectedIndex = 0;
        _cmbCategoryFilter.SelectedIndexChanged += (_, _) => RefreshGrid();

        pnlTop.Controls.AddRange([_lblCurrentFolder, _lblSecurityStatus, _chkRevealSecrets, btnAdd, btnDelete, btnSaveZkv, btnLoadZkv, _cmbFormatterStrategy, _txtSearch, _cmbCategoryFilter]);

        _gridEntries = new DataGridView
        {
            Dock = DockStyle.Fill,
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
        _gridEntries.Columns.Add("Entropy", "Ентропія (Extension)");
        _gridEntries.Columns.Add("FormattedView", "Подання запису");

        _gridEntries.Columns["Category"]!.FillWeight = 11;
        _gridEntries.Columns["Title"]!.FillWeight = 21;
        _gridEntries.Columns["Entropy"]!.FillWeight = 14;
        _gridEntries.Columns["FormattedView"]!.FillWeight = 54;

        rightLayout.Controls.Add(pnlTop, 0, 0);
        rightLayout.Controls.Add(_gridEntries, 0, 1);
        splitContainer.Panel2.Controls.Add(rightLayout);

        // --- НИЖНЯ ПАНЕЛЬ: Журнал ---
        var grpLog = new GroupBox
        {
            Text = "Журнал подій, винятків та метаданих",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };
        _lstLifecycleLog = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9.5f)
        };
        grpLog.Controls.Add(_lstLifecycleLog);

        mainLayout.Controls.Add(splitContainer, 0, 0);
        mainLayout.Controls.Add(grpLog, 0, 1);

        Controls.Add(mainLayout);
        Controls.Add(menuStrip); // MenuStrip додається останнім, щоб Dock=Top став над mainLayout
    }
    private void CreateSubFolder()
    {
        string folderName = Microsoft.VisualBasic.Interaction.InputBox(
            $"Введіть назву нової підпапки всередині '{_selectedFolder.Title}':", "Нова група", "Новий проєкт");
        if (string.IsNullOrWhiteSpace(folderName)) return;

        var newFolder = new VaultTree(folderName, "Користувач");
        _selectedFolder.Insert(newFolder);
        _securityService.NotifyNodeAdded(newFolder);
    }

    private void AddNewEntryToFolder()
    {
        using var dialog = new EntryEditorForm();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultItem == null) return;

        if (dialog.ResultItem is IValidatable validatable && !validatable.Validate(out string error))
            throw new VaultValidationException(error);

        if (_selectedFolder.GetAllItemsRecursive().Any(x => x == dialog.ResultItem))
            throw new VaultDuplicateException(dialog.ResultItem.Title);

        _selectedFolder.Insert(dialog.ResultItem);
        _securityService.NotifyNodeAdded(dialog.ResultItem);
    }

    private void DeleteSelectedEntry()
    {
        if (_gridEntries.SelectedRows.Count == 0 || _gridEntries.SelectedRows[0].Tag is not VaultItem selected) return;
        _selectedFolder.Remove(selected);
        _securityService.NotifyNodeRemoved(selected);
    }

    private void RebuildFolderTree()
    {
        _treeFolders.Nodes.Clear();
        _treeFolders.Nodes.Add(BuildTreeNode(_rootVault));
        _treeFolders.ExpandAll();
    }

    private static TreeNode BuildTreeNode(VaultTree folder)
    {
        var node = new TreeNode($"📁 {folder.Title} ({folder.GetTotalItemsCount()})") { Tag = folder };
        foreach (var subFolder in folder.Children.OfType<VaultTree>())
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
            // Виклик методу розширення string.CalculateEntropyBits()
            double entropy = item.ReadSecretForExport().CalculateEntropyBits();
            int idx = _gridEntries.Rows.Add(item.GetCategory(), item.Title, $"{entropy} біт", _activeFormatter(item, _revealSecrets));
            _gridEntries.Rows[idx].Tag = item;
        }
    }
}