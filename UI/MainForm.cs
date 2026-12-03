using ZeroKnowledgeVault.Application;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Storage;

namespace ZeroKnowledgeVault.UI;

public partial class MainForm : Form
{
    private readonly VaultContainer _vault = new();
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
        // Поліморфне наповнення контейнера об'єктами різних похідних класів
        _vault += new PasswordEntry("GitHub Enterprise", "architect@company.ua", "Tr0ub4dor&3_2026", "https://github.com");
        _vault += new LicenseKeyEntry("JetBrains Rider 2026", "JetBrains All Products", "JB26-9981-XKLP-4410", 3);
        _vault += new SecureNoteEntry("AWS Root Recovery Codes", "8812-4410, 9921-0032, 7741-5519", "#aws #critical", true);
        _vault += new PasswordEntry("Портал Дія.Бізнес", "fop_ivanenko", "Diia#Secure2026!", "https://business.diia.gov.ua");

        RefreshGrid();
    }

    private void InitializeUI()
    {
        Text = "Zero-Knowledge Password Vault — Лабораторна №3 (Успадкування та Поліморфізм)";
        Size = new Size(1020, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        // Головне меню (вимога варіанту C# з методички)
        var menuStrip = new MenuStrip();
        var menuVault = new ToolStripMenuItem("Сховище");
        menuVault.DropDownItems.Add("Додати новий запис...", null, (_, _) => AddNewEntry());
        menuVault.DropDownItems.Add("Редагувати обраний...", null, (_, _) => EditSelectedEntry());
        menuVault.DropDownItems.Add("Клонувати обраний (поліморфний Clone)", null, (_, _) => CloneSelectedEntry());
        menuVault.DropDownItems.Add("Видалити обраний", null, (_, _) => DeleteSelectedEntry());
        menuVault.DropDownItems.Add(new ToolStripSeparator());
        menuVault.DropDownItems.Add("Статичний реєстр об'єктів (VaultItem.GetRegistryReport)", null, (_, _) =>
            MessageBox.Show(VaultItem.GetRegistryReport(), "Статичні компоненти базового класу"));

        menuStrip.Items.Add(menuVault);
        MainMenuStrip = menuStrip;

        // Панель керування (пошук, фільтрація, сортування, CRUD)
        var pnlTop = new Panel { Location = new Point(15, 35), Size = new Size(975, 85), BorderStyle = BorderStyle.FixedSingle };

        var btnAdd = new Button { Text = "+ Додати запис", Location = new Point(12, 12), Width = 130, Height = 30, BackColor = Color.FromArgb(230, 244, 234) };
        btnAdd.Click += (_, _) => AddNewEntry();

        var btnEdit = new Button { Text = "Редагувати", Location = new Point(150, 12), Width = 110, Height = 30 };
        btnEdit.Click += (_, _) => EditSelectedEntry();

        var btnDelete = new Button { Text = "Видалити", Location = new Point(268, 12), Width = 100, Height = 30, BackColor = Color.FromArgb(252, 232, 230) };
        btnDelete.Click += (_, _) => DeleteSelectedEntry();

        var btnShowPolymorphic = new Button { Text = "Віртуальний Show()", Location = new Point(378, 12), Width = 155, Height = 30 };
        btnShowPolymorphic.Click += (_, _) =>
        {
            if (GetSelectedItem() is VaultItem item)
                MessageBox.Show(item.Show(_revealSecrets), $"Поліморфний виклик {item.GetType().Name}.Show()");
        };

        _chkRevealSecrets = new CheckBox { Text = "Показувати секрети в таблиці", Location = new Point(745, 16), AutoSize = true };
        _chkRevealSecrets.CheckedChanged += (_, _) =>
        {
            _revealSecrets = _chkRevealSecrets.Checked;
            RefreshGrid();
        };

        // Другий рядок панелі: Пошук та сортування
        pnlTop.Controls.Add(new Label { Text = "Пошук:", Location = new Point(12, 53), AutoSize = true });
        _txtSearch = new TextBox { Location = new Point(68, 50), Width = 200 };
        _txtSearch.TextChanged += (_, _) => RefreshGrid();

        pnlTop.Controls.Add(new Label { Text = "Категорія:", Location = new Point(280, 53), AutoSize = true });
        _cmbCategoryFilter = new ComboBox { Location = new Point(355, 50), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbCategoryFilter.Items.AddRange(["Усі категорії", "Пароль", "Ліцензія", "Нотатка"]);
        _cmbCategoryFilter.SelectedIndex = 0;
        _cmbCategoryFilter.SelectedIndexChanged += (_, _) => RefreshGrid();

        pnlTop.Controls.Add(new Label { Text = "Сортування:", Location = new Point(520, 53), AutoSize = true });
        _cmbSortField = new ComboBox { Location = new Point(605, 50), Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbSortField.Items.AddRange(["За назвою (А -> Я)", "За назвою (Я -> А)", "За категорією", "За датою створення"]);
        _cmbSortField.SelectedIndex = 0;
        _cmbSortField.SelectedIndexChanged += (_, _) => ApplySorting();

        _lblStats = new Label { Text = "Записів: 0", Location = new Point(815, 53), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

        pnlTop.Controls.AddRange([btnAdd, btnEdit, btnDelete, btnShowPolymorphic, _chkRevealSecrets, _txtSearch, _cmbCategoryFilter, _cmbSortField, _lblStats]);

        // Таблиця записів
        _gridEntries = new DataGridView
        {
            Location = new Point(15, 130),
            Size = new Size(975, 340),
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
        _gridEntries.Columns.Add("Target", "Деталі (Логін / Продукт / Теги)");
        _gridEntries.Columns.Add("PolymorphicView", "Віртуальний вивід Show()");
        _gridEntries.Columns.Add("Created", "Створено");

        _gridEntries.Columns["Category"]!.FillWeight = 12;
        _gridEntries.Columns["Title"]!.FillWeight = 20;
        _gridEntries.Columns["Target"]!.FillWeight = 25;
        _gridEntries.Columns["PolymorphicView"]!.FillWeight = 33;
        _gridEntries.Columns["Created"]!.FillWeight = 10;

        // Журнал подій
        var grpLog = new GroupBox { Text = "Журнал поліморфних операцій та статичного реєстру", Location = new Point(15, 480), Size = new Size(975, 150) };
        _lstLifecycleLog = new ListBox { Location = new Point(12, 22), Size = new Size(950, 118), Font = new Font("Consolas", 9f) };
        grpLog.Controls.Add(_lstLifecycleLog);

        Controls.AddRange([menuStrip, pnlTop, _gridEntries, grpLog]);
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
                MessageBox.Show(ex.Message, "Помилка додавання", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void EditSelectedEntry()
    {
        if (GetSelectedItem() is not VaultItem selected)
        {
            MessageBox.Show("Оберіть запис у таблиці для редагування.", "Підказка");
            return;
        }

        int actualIndex = _vault.GetAll().ToList().IndexOf(selected);
        using var dialog = new EntryEditorForm(selected);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.ResultItem != null)
        {
            _vault.ReplaceAt(actualIndex, dialog.ResultItem);
            RefreshGrid();
        }
    }

    private void CloneSelectedEntry()
    {
        if (GetSelectedItem() is not VaultItem selected) return;
        // Поліморфне клонування без перевірки конкретного типу через if/switch!
        VaultItem copy = selected.Clone();
        _vault += copy;
        RefreshGrid();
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
            case 0: _vault.SortByTitle(ascending: true); break;
            case 1: _vault.SortByTitle(ascending: false); break;
            case 2: _vault.SortByCategory(); break;
            case 3: _vault.SortByCreatedDate(ascending: true); break;
        }
        RefreshGrid();
    }

    private VaultItem? GetSelectedItem()
    {
        if (_gridEntries.SelectedRows.Count == 0) return null;
        return _gridEntries.SelectedRows[0].Tag as VaultItem;
    }

    private void RefreshGrid()
    {
        _gridEntries.Rows.Clear();
        var filtered = _vault.Search(_txtSearch.Text, _cmbCategoryFilter.SelectedItem?.ToString()).ToList();

        foreach (VaultItem item in filtered)
        {
            // Поліморфний виклик віртуальних та абстрактних методів через посилання базового типу VaultItem
            int rowIdx = _gridEntries.Rows.Add(
                item.GetCategory(),
                item.Title,
                item.GetPrimaryTarget(),
                item.Show(_revealSecrets),
                item.CreatedAt.ToString("HH:mm:ss"));

            _gridEntries.Rows[rowIdx].Tag = item;
        }

        _lblStats.Text = $"Показано: {filtered.Count} з {_vault.Count}";
    }
}