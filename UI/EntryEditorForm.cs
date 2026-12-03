using ZeroKnowledgeVault.Crypto;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.UI;

public class EntryEditorForm : Form
{
    private ComboBox _cmbType = null!;
    private TextBox _txtTitle = null!;
    private TextBox _txtSecret = null!;
    private Button _btnGenerate = null!;

    private Label _lblField1 = null!;
    private TextBox _txtField1 = null!;
    private Label _lblField2 = null!;
    private TextBox _txtField2 = null!;
    private NumericUpDown _numActivations = null!;
    private CheckBox _chkPinned = null!;

    private CheckBox _chkHasExpiration = null!;
    private DateTimePicker _dtpExpiresAt = null!;

    public VaultItem? ResultItem { get; private set; }

    public EntryEditorForm(VaultItem? existingItem = null)
    {
        InitializeUI();

        if (existingItem != null)
        {
            Text = "Редагування запису сховища";
            _cmbType.Enabled = false;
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
        Size = new Size(470, 385);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        Controls.Add(new Label { Text = "Тип запису:", Location = new Point(20, 22), AutoSize = true });
        _cmbType = new ComboBox { Location = new Point(155, 19), Width = 275, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbType.Items.AddRange(["Пароль (PasswordEntry)", "Ліцензійний ключ (LicenseKeyEntry)", "Секретна нотатка (SecureNoteEntry)"]);
        _cmbType.SelectedIndexChanged += (_, _) => UpdateDynamicFields();

        Controls.Add(new Label { Text = "Назва запису:", Location = new Point(20, 62), AutoSize = true });
        _txtTitle = new TextBox { Location = new Point(155, 59), Width = 275 };

        _lblField1 = new Label { Text = "Логін:", Location = new Point(20, 102), AutoSize = true };
        _txtField1 = new TextBox { Location = new Point(155, 99), Width = 275 };

        _lblField2 = new Label { Text = "URL сайту:", Location = new Point(20, 142), AutoSize = true };
        _txtField2 = new TextBox { Location = new Point(155, 139), Width = 275 };

        _numActivations = new NumericUpDown { Location = new Point(155, 139), Width = 100, Minimum = 1, Maximum = 999, Value = 1, Visible = false };
        _chkPinned = new CheckBox { Text = "Закріпити нотатку зверху", Location = new Point(155, 141), AutoSize = true, Visible = false };

        Controls.Add(new Label { Text = "Секрет / Ключ:", Location = new Point(20, 182), AutoSize = true });
        _txtSecret = new TextBox { Location = new Point(155, 179), Width = 180 };

        _btnGenerate = new Button { Text = "Згенерувати", Location = new Point(340, 177), Width = 90, Height = 27 };
        _btnGenerate.Click += (_, _) => _txtSecret.Text = PasswordGenerator.Generate(16, true);

        _chkHasExpiration = new CheckBox { Text = "Обмежений строк дії (IExpirable):", Location = new Point(20, 222), AutoSize = true };
        _chkHasExpiration.CheckedChanged += (_, _) => _dtpExpiresAt.Enabled = _chkHasExpiration.Checked;

        _dtpExpiresAt = new DateTimePicker { Location = new Point(265, 219), Width = 165, Format = DateTimePickerFormat.Short, Enabled = false, Value = DateTime.Today.AddMonths(3) };

        var btnSave = new Button { Text = "Зберегти", Location = new Point(220, 280), Width = 100, Height = 32, BackColor = Color.FromArgb(230, 244, 234) };
        btnSave.Click += BtnSave_Click;

        var btnCancel = new Button { Text = "Скасувати", Location = new Point(330, 280), Width = 100, Height = 32 };
        btnCancel.Click += (_, _) => DialogResult = DialogResult.Cancel;

        Controls.AddRange([_cmbType, _txtTitle, _lblField1, _txtField1, _lblField2, _txtField2, _numActivations, _chkPinned, _txtSecret, _btnGenerate, _chkHasExpiration, _dtpExpiresAt, btnSave, btnCancel]);
    }

    private void UpdateDynamicFields()
    {
        _txtField2.Visible = false;
        _numActivations.Visible = false;
        _chkPinned.Visible = false;

        switch (_cmbType.SelectedIndex)
        {
            case 0:
                _lblField1.Text = "Логін / Email:";
                _lblField2.Text = "URL вебсайту:";
                _txtField2.Visible = true;
                _chkHasExpiration.Enabled = true;
                _btnGenerate.Visible = true;
                break;
            case 1:
                _lblField1.Text = "Назва ПЗ:";
                _lblField2.Text = "Макс. активацій:";
                _numActivations.Visible = true;
                _chkHasExpiration.Enabled = true;
                _btnGenerate.Visible = false;
                break;
            case 2:
                _lblField1.Text = "Теги (#робота):";
                _lblField2.Text = "Пріоритет:";
                _chkPinned.Visible = true;
                _chkHasExpiration.Checked = false;
                _chkHasExpiration.Enabled = false;
                _btnGenerate.Visible = false;
                break;
        }
    }

    private void LoadExistingItem(VaultItem item)
    {
        _txtTitle.Text = item.Title;
        _txtSecret.Text = item.ReadSecretForExport();

        if (item is IExpirable exp && exp.ExpiresAt.HasValue)
        {
            _chkHasExpiration.Checked = true;
            _dtpExpiresAt.Value = exp.ExpiresAt.Value;
        }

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
            DateTime? expDate = _chkHasExpiration.Checked ? _dtpExpiresAt.Value.Date : null;

            ResultItem = _cmbType.SelectedIndex switch
            {
                0 => new PasswordEntry(_txtTitle.Text, _txtField1.Text, _txtSecret.Text, _txtField2.Text, expDate),
                1 => new LicenseKeyEntry(_txtTitle.Text, _txtField1.Text, _txtSecret.Text, (int)_numActivations.Value, expDate),
                2 => new SecureNoteEntry(_txtTitle.Text, _txtSecret.Text, _txtField1.Text, _chkPinned.Checked),
                _ => throw new InvalidOperationException("Невідомий тип запису.")
            };

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}