using ZeroKnowledgeVault.Domain;

namespace ZeroKnowledgeVault.UI;

/// <summary>
/// Діалогове вікно створення або редагування поліморфного запису сховища.
/// </summary>
public class EntryEditorForm : Form
{
    private ComboBox _cmbType = null!;
    private TextBox _txtTitle = null!;
    private TextBox _txtSecret = null!;

    // Поля специфічні для конкретних нащадків
    private Label _lblField1 = null!;
    private TextBox _txtField1 = null!;
    private Label _lblField2 = null!;
    private TextBox _txtField2 = null!;
    private NumericUpDown _numActivations = null!;
    private CheckBox _chkPinned = null!;

    public VaultItem? ResultItem { get; private set; }

    public EntryEditorForm(VaultItem? existingItem = null)
    {
        InitializeUI();

        if (existingItem != null)
        {
            Text = "Редагування запису сховища";
            _cmbType.Enabled = false; // При редагуванні тип запису фіксований
            LoadExistingItem(existingItem);
        }
        else
        {
            Text = "Новий запис у сховищі";
            _cmbType.SelectedIndex = 0;
        }
    }

    private void InitializeUI()
    {
        Size = new Size(440, 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        Controls.Add(new Label { Text = "Тип запису:", Location = new Point(20, 22), AutoSize = true });
        _cmbType = new ComboBox
        {
            Location = new Point(150, 19),
            Width = 250,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbType.Items.AddRange(["Пароль (PasswordEntry)", "Ліцензійний ключ (LicenseKeyEntry)", "Секретна нотатка (SecureNoteEntry)"]);
        _cmbType.SelectedIndexChanged += (_, _) => UpdateDynamicFields();

        Controls.Add(new Label { Text = "Назва запису:", Location = new Point(20, 62), AutoSize = true });
        _txtTitle = new TextBox { Location = new Point(150, 59), Width = 250 };

        _lblField1 = new Label { Text = "Логін:", Location = new Point(20, 102), AutoSize = true };
        _txtField1 = new TextBox { Location = new Point(150, 99), Width = 250 };

        _lblField2 = new Label { Text = "URL сайту:", Location = new Point(20, 142), AutoSize = true };
        _txtField2 = new TextBox { Location = new Point(150, 139), Width = 250 };

        _numActivations = new NumericUpDown { Location = new Point(150, 139), Width = 100, Minimum = 1, Maximum = 999, Value = 1, Visible = false };
        _chkPinned = new CheckBox { Text = "Закріпити нотатку зверху", Location = new Point(150, 141), AutoSize = true, Visible = false };

        Controls.Add(new Label { Text = "Секрет / Ключ:", Location = new Point(20, 182), AutoSize = true });
        _txtSecret = new TextBox { Location = new Point(150, 179), Width = 250 };

        var btnSave = new Button { Text = "Зберегти", Location = new Point(190, 235), Width = 100, Height = 32, BackColor = Color.FromArgb(230, 244, 234) };
        btnSave.Click += BtnSave_Click;

        var btnCancel = new Button { Text = "Скасувати", Location = new Point(300, 235), Width = 100, Height = 32 };
        btnCancel.Click += (_, _) => DialogResult = DialogResult.Cancel;

        Controls.AddRange([_cmbType, _txtTitle, _lblField1, _txtField1, _lblField2, _txtField2, _numActivations, _chkPinned, _txtSecret, btnSave, btnCancel]);
    }

    private void UpdateDynamicFields()
    {
        _txtField2.Visible = false;
        _numActivations.Visible = false;
        _chkPinned.Visible = false;

        switch (_cmbType.SelectedIndex)
        {
            case 0: // PasswordEntry
                _lblField1.Text = "Логін / Email:";
                _lblField2.Text = "URL вебсайту:";
                _txtField2.Visible = true;
                break;
            case 1: // LicenseKeyEntry
                _lblField1.Text = "Назва ПЗ:";
                _lblField2.Text = "Макс. активацій:";
                _numActivations.Visible = true;
                break;
            case 2: // SecureNoteEntry
                _lblField1.Text = "Теги (#робота):";
                _lblField2.Text = "Пріоритет:";
                _chkPinned.Visible = true;
                break;
        }
    }

    private void LoadExistingItem(VaultItem item)
    {
        _txtTitle.Text = item.Title;

        if (item is PasswordEntry pwd)
        {
            _cmbType.SelectedIndex = 0;
            _txtField1.Text = pwd.Username;
            _txtField2.Text = pwd.Url;
        }
        else if (item is LicenseKeyEntry lic)
        {
            _cmbType.SelectedIndex = 1;
            _txtField1.Text = lic.ProductName;
            _numActivations.Value = lic.MaxActivations;
        }
        else if (item is SecureNoteEntry note)
        {
            _cmbType.SelectedIndex = 2;
            _txtField1.Text = note.Tags;
            _chkPinned.Checked = note.IsPinned;
        }
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        try
        {
            ResultItem = _cmbType.SelectedIndex switch
            {
                0 => new PasswordEntry(_txtTitle.Text, _txtField1.Text, _txtSecret.Text, _txtField2.Text),
                1 => new LicenseKeyEntry(_txtTitle.Text, _txtField1.Text, _txtSecret.Text, (int)_numActivations.Value),
                2 => new SecureNoteEntry(_txtTitle.Text, _txtSecret.Text, _txtField1.Text, _chkPinned.Checked),
                _ => throw new InvalidOperationException("Невідомий тип запису.")
            };

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка валідації", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}