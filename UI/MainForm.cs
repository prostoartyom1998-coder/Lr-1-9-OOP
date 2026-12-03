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
    private readonly VaultFolder _rootVault = new("Головне сховище (Root)", "Архітектор безпеки", "Кореневий контейнер Zero-Knowledge");
    private VaultFolder _selectedFolder;

    private readonly VaultContainer _flatSearchBuffer = new();
    private readonly ICryptoProvider _cryptoProvider = new AesGcmCryptoProvider();
    private readonly IDataExporter[] _exporters = [new JsonDataExporter(), new XmlDataExporter()];

    private bool _revealSecrets;
    private TreeView _treeFolders = null!;
    private DataGridView _gridEntries = null!;
    private TextBox _txtSearch = null!;
    private ComboBox _cmbCategoryFilter = null!;
    private CheckBox _chkRevealSecrets = null!;
    private ListBox _lstLifecycleLog = null!;
    private Label _lblCurrentFolder = null!;

    public MainForm()
    {
        _selectedFolder = _rootVault;
        InitializeUI();

        LifecycleLogger.OnLogAdded += msg =>
        {
            if (_lstLifecycleLog.InvokeRequired)
                _lstLifecycleLog.Invoke(() => _lstLifecycleLog.Items.Insert(0, msg));
            else
                _lstLifecycleLog.Items.Insert(0, msg);
        };

        SeedHierarchicalData();
    }

    private void SeedHierarchicalData()
    {
        // Побудова ієрархії об'єктів-груп згідно з методичними вказівками Лаби №5:
        // Root -> Папка "Робота" (з підпапкою "Хмарна інфраструктура") + Папка "Особисте"
        var workFolder = new VaultFolder("Робота та DevOps", "TeamLead", "Корпоративні облікові записи");
        var cloudSubFolder = new VaultFolder("Хмарна інфраструктура", "DevOps Engineer", "AWS / Azure доступи");
        var personalFolder = new VaultFolder("Особисте та Фінанси", "Власник", "Приватні ключі та нотатки");

        cloudSubFolder.Insert(new PasswordEntry("AWS Root Console", "ops@company.ua", "Aws#9912_Secure!", "https://aws.amazon.com", DateTime.Today.AddDays(60)));
        cloudSubFolder.Insert(new SecureNoteEntry("AWS Root Recovery Codes", "8812-4410, 9921-0032, 7741-5519", "#aws #critical", true));

        workFolder.Insert(new PasswordEntry("GitHub Enterprise", "architect@company.ua", "Tr0ub4dor&3_2026", "https://github.com", DateTime.Today.AddDays(45)));
        workFolder.Insert(new PasswordEntry("Старий корпоративний VPN", "vpn_user", "OldPass123", "https://vpn.company.ua", DateTime.Today.AddDays(-5)));
        workFolder.Insert(new LicenseKeyEntry("JetBrains Rider 2026", "JetBrains All Products", "JB26-9981-XKLP-4410", 3, DateTime.Today.AddMonths(8)));
        workFolder.Insert(cloudSubFolder); // Вкладена підгрупа

        personalFolder.Insert(new PasswordEntry("Портал Дія.Бізнес", "fop_ivanenko", "Diia#Secure2026!", "https://business.diia.gov.ua", DateTime.Today.AddDays(120)));
        personalFolder.Insert(new SecureNoteEntry("Резервний PIN сейфа", "Код: 4829-10", "#home #pin", false));

        _rootVault.Insert(workFolder);
        _rootVault.Insert(personalFolder);

        RebuildFolderTree();
        RefreshGrid();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Лабораторна №5 (Ієрархія груп, Composite та Ітератори)";
        Size = new Size(1160, 720);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        // Меню
        var menuStrip = new MenuStrip();
        var menuGroups = new ToolStripMenuItem("Групи та Ітератор (Лаба 5)");
        menuGroups.DropDownItems.Add("Створити підпапку в обраній групі...", null, (_, _) => CreateSubFolder());
        menuGroups.DropDownItems.Add("Ітератор ForEach: знайти всі прострочені в групі", null, (_, _) => RunIteratorExpiredAudit());
        menuGroups.DropDownItems.Add("Ітератор ForEach: аудит слабких паролів (< 75 балів)", null, (_, _) => RunIteratorWeakPasswordsAudit());
        menuGroups.DropDownItems.Add("Обійти всю групу через foreach (IEnumerable)", null, (_, _) => RunStandardForeachDemo());

        var menuTransfer = new ToolStripMenuItem("Експорт / Імпорт (IDataExporter)");
        foreach (var exporter in _exporters)
        {
            menuTransfer.DropDownItems.Add($"Експортувати обрану групу у {exporter.FormatName}...", null, (_, _) => RunExport(exporter));
            menuTransfer.DropDownItems.Add($"Імпортувати з {exporter.FormatName} в обрану групу...", null, (_, _) => RunImport(exporter));
            menuTransfer.DropDownItems.Add(new ToolStripSeparator());
        }

        menuStrip.Items.AddRange([menuGroups, menuTransfer]);
        MainMenuStrip = menuStrip;

        // Ліва панель: Дерево груп (TreeView)
        var grpTree = new GroupBox { Text = "Ієрархія груп сховища (VaultGroup)", Location = new Point(15, 35), Size = new Size(290, 460) };
        _treeFolders = new TreeView
        {
            Location = new Point(10, 25),
            Size = new Size(270, 385),
            HideSelection = false,
            Font = new Font("Segoe UI", 9.5f)
        };
        _treeFolders.AfterSelect += (_, e) =>
        {
            if (e.Node?.Tag is VaultFolder folder)
            {
                _selectedFolder = folder;
                RefreshGrid();
            }
        };

        var btnNewFolder = new Button { Text = "+ Нова підпапка", Location = new Point(10, 418), Width = 130, Height = 30 };
        btnNewFolder.Click += (_, _) => CreateSubFolder();

        var btnAuditFolder = new Button { Text = "Ітератор (Аудит)", Location = new Point(148, 418), Width = 132, Height = 30, BackColor = Color.FromArgb(232, 240, 254) };
        btnAuditFolder.Click += (_, _) => RunIteratorExpiredAudit();

        grpTree.Controls.AddRange([_treeFolders, btnNewFolder, btnAuditFolder]);

        // Права верхня панель керування
        var pnlTop = new Panel { Location = new Point(315, 35), Size = new Size(815, 90), BorderStyle = BorderStyle.FixedSingle };

        _lblCurrentFolder = new Label
        {
            Text = "Обрана група: Головне сховище",
            Location = new Point(12, 10),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 65, 130)
        };

        var btnAdd = new Button { Text = "+ Додати запис у групу", Location = new Point(12, 42), Width = 165, Height = 32, BackColor = Color.FromArgb(230, 244, 234) };
        btnAdd.Click += (_, _) => AddNewEntryToFolder();

        var btnDelete = new Button { Text = "Видалити запис", Location = new Point(185, 42), Width = 125, Height = 32, BackColor = Color.FromArgb(252, 232, 230) };
        btnDelete.Click += (_, _) => DeleteSelectedEntry();

        var btnTestAes = new Button { Text = "AES-256-GCM Тест", Location = new Point(318, 42), Width = 135, Height = 32 };
        btnTestAes.Click += (_, _) => TestEncryptSelected();

        pnlTop.Controls.Add(new Label { Text = "Пошук:", Location = new Point(465, 49), AutoSize = true });
        _txtSearch = new TextBox { Location = new Point(518, 46), Width = 145 };
        _txtSearch.TextChanged += (_, _) => RefreshGrid();

        _cmbCategoryFilter = new ComboBox { Location = new Point(670, 46), Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbCategoryFilter.Items.AddRange(["Усі категорії", "Пароль", "Ліцензія", "Нотатка"]);
        _cmbCategoryFilter.SelectedIndex = 0;
        _cmbCategoryFilter.SelectedIndexChanged += (_, _) => RefreshGrid();

        _chkRevealSecrets = new CheckBox { Text = "Показувати секрети", Location = new Point(645, 11), AutoSize = true };
        _chkRevealSecrets.CheckedChanged += (_, _) => { _revealSecrets = _chkRevealSecrets.Checked; RefreshGrid(); };

        pnlTop.Controls.AddRange([_lblCurrentFolder, btnAdd, btnDelete, btnTestAes, _txtSearch, _cmbCategoryFilter, _chkRevealSecrets]);

        // Таблиця елементів обраної групи
        _gridEntries = new DataGridView
        {
            Location = new Point(315, 135),
            Size = new Size(815, 360),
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
        _gridEntries.Columns.Add("Expiration", "Строк дії");
        _gridEntries.Columns.Add("PolymorphicView", "Віртуальний вивід Show()");

        _gridEntries.Columns["Category"]!.FillWeight = 13;
        _gridEntries.Columns["Title"]!.FillWeight = 22;
        _gridEntries.Columns["Expiration"]!.FillWeight = 20;
        _gridEntries.Columns["PolymorphicView"]!.FillWeight = 45;

        // Журнал
        var grpLog = new GroupBox { Text = "Журнал операцій ієрархії та ітераторів", Location = new Point(15, 505), Size = new Size(1115, 160) };
        _lstLifecycleLog = new ListBox { Location = new Point(12, 22), Size = new Size(1090, 128), Font = new Font("Consolas", 9f) };
        grpLog.Controls.Add(_lstLifecycleLog);

        Controls.AddRange([menuStrip, grpTree, pnlTop, _gridEntries, grpLog]);
    }

    private void RebuildFolderTree()
    {
        _treeFolders.Nodes.Clear();
        TreeNode rootNode = BuildTreeNode(_rootVault);
        _treeFolders.Nodes.Add(rootNode);
        _treeFolders.ExpandAll();
    }

    private static TreeNode BuildTreeNode(VaultFolder folder)
    {
        var node = new TreeNode($"📁 {folder.Title} ({folder.GetTotalItemsCount()})") { Tag = folder };
        foreach (var subFolder in folder.Children.OfType<VaultFolder>())
        {
            node.Nodes.Add(BuildTreeNode(subFolder));
        }
        return node;
    }

    private void CreateSubFolder()
    {
        string folderName = Microsoft.VisualBasic.Interaction.InputBox(
            $"Введіть назву нової підпапки всередині '{_selectedFolder.Title}':",
            "Нова група (VaultFolder)",
            "Новий проєкт");

        if (string.IsNullOrWhiteSpace(folderName)) return;

        var newFolder = new VaultFolder(folderName, "Користувач", "Користувацька група");
        _selectedFolder.Insert(newFolder);
        RebuildFolderTree();
    }

    /// <summary>
    /// Демонстрація власного методу-ітератора VaultFolder.ForEach(action, predicate).
    /// </summary>
    private void RunIteratorExpiredAudit()
    {
        var expiredReport = new List<string>();

        // Виклик методу-ітератора з предикатом фільтрації по всьому піддереву обраної папки
        _selectedFolder.ForEach(
            action: node => expiredReport.Add($"• [{node.GetCategory()}] {node.Title}"),
            filter: node => node is IExpirable exp && exp.IsExpired()
        );

        LifecycleLogger.Log($"[Iterator ForEach] Аудит прострочених у групі '{_selectedFolder.Title}': знайдено {expiredReport.Count}.");

        string msg = expiredReport.Count == 0
            ? $"У групі '{_selectedFolder.Title}' (та її підгрупах) прострочених записів немає."
            : $"Ітератор виявив прострочені записи в '{_selectedFolder.Title}':\n\n" + string.Join("\n", expiredReport);

        MessageBox.Show(msg, "Результат методу-ітератора ForEach");
    }

    private void RunIteratorWeakPasswordsAudit()
    {
        var weakPasswords = new List<string>();

        _selectedFolder.ForEach(
            action: node =>
            {
                if (node is PasswordEntry pwd)
                    weakPasswords.Add($"• {pwd.Title} (Логін: {pwd.Username}) — надійність {pwd.StrengthScore}/100");
            },
            filter: node => node is PasswordEntry pwd && pwd.StrengthScore < 75
        );

        string msg = weakPasswords.Count == 0
            ? $"У групі '{_selectedFolder.Title}' усі паролі мають високу надійність (>= 75)."
            : $"Слабкі паролі в групі '{_selectedFolder.Title}':\n\n" + string.Join("\n", weakPasswords);

        MessageBox.Show(msg, "Ітератор: аудит надійності паролів");
    }

    private void RunStandardForeachDemo()
    {
        // Демонстрація реалізації IEnumerable<VaultNode> через стандартний цикл foreach
        var allNodes = new List<string>();
        foreach (VaultNode node in _selectedFolder)
        {
            allNodes.Add($"[{node.GetCategory()}] {node.Title}");
        }

        MessageBox.Show(
            $"Обхід групи '{_selectedFolder.Title}' через IEnumerable<VaultNode> (усього вузлів: {allNodes.Count}):\n\n" +
            string.Join("\n", allNodes),
            "Стандартний ітератор foreach");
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
            RebuildFolderTree();
            RefreshGrid();
        }
    }

    private void DeleteSelectedEntry()
    {
        if (_gridEntries.SelectedRows.Count == 0) return;
        if (_gridEntries.SelectedRows[0].Tag is not VaultItem selected) return;

        _selectedFolder.Remove(selected);
        RebuildFolderTree();
        RefreshGrid();
    }

    private void RunExport(IDataExporter exporter)
    {
        using var sfd = new SaveFileDialog
        {
            Filter = $"{exporter.FormatName} файли (*.{exporter.FileExtension})|*.{exporter.FileExtension}",
            FileName = $"{_selectedFolder.Title}_export.{exporter.FileExtension}"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var itemsToExport = _selectedFolder.GetAllItemsRecursive();
        File.WriteAllText(sfd.FileName, exporter.Export(itemsToExport), Encoding.UTF8);
        LifecycleLogger.Log($"[Export {exporter.FormatName}] Експортовано {itemsToExport.Count} записів з групи '{_selectedFolder.Title}'.");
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
            _selectedFolder.Insert(item);

        RebuildFolderTree();
        RefreshGrid();
        LifecycleLogger.Log($"[Import {exporter.FormatName}] Імпортовано {imported.Count} записів у групу '{_selectedFolder.Title}'.");
    }

    private void TestEncryptSelected()
    {
        if (_gridEntries.SelectedRows.Count == 0 || _gridEntries.SelectedRows[0].Tag is not VaultItem selected) return;

        using var key = new SecureKey("MasterPassword2026!", RandomNumberGenerator.GetBytes(16));
        byte[] cipher = _cryptoProvider.Encrypt(Encoding.UTF8.GetBytes(selected.Show(true)), key);
        string decrypted = Encoding.UTF8.GetString(_cryptoProvider.Decrypt(cipher, key));

        MessageBox.Show($"Зашифровано ({cipher.Length} байт) та розшифровано:\n{decrypted}", _cryptoProvider.AlgorithmName);
    }

    private void RefreshGrid()
    {
        _lblCurrentFolder.Text = $"Група: {_selectedFolder.Title} | Власник: {_selectedFolder.Owner} | Усього записів: {_selectedFolder.GetTotalItemsCount()}";
        _gridEntries.Rows.Clear();

        IEnumerable<VaultItem> items = _selectedFolder.GetAllItemsRecursive();

        string cat = _cmbCategoryFilter.SelectedItem?.ToString() ?? "Усі категорії";
        if (cat != "Усі категорії")
            items = items.Where(x => x.GetCategory() == cat);

        if (!string.IsNullOrWhiteSpace(_txtSearch.Text))
        {
            string q = _txtSearch.Text.Trim();
            items = items.Where(x => x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || x.GetPrimaryTarget().Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var item in items)
        {
            string expText = "Безстроково";
            bool isExpired = false;
            if (item is IExpirable exp && exp.ExpiresAt.HasValue)
            {
                isExpired = exp.IsExpired();
                expText = isExpired ? $"ПРОСТРОЧЕНО ({exp.ExpiresAt:dd.MM.yyyy})" : $"До {exp.ExpiresAt:dd.MM.yyyy}";
            }

            int idx = _gridEntries.Rows.Add(item.GetCategory(), item.Title, expText, item.Show(_revealSecrets));
            _gridEntries.Rows[idx].Tag = item;
            if (isExpired)
                _gridEntries.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255, 235, 238);
        }
    }
}