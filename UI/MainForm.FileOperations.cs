using ZeroKnowledgeVault.Application;

namespace ZeroKnowledgeVault.UI;

/// <summary>
/// Друга частина partial-класу MainForm: ізольована логіка файлових операцій.
/// </summary>
public partial class MainForm
{
    // Реалізація часткового методу (partial method)
    partial void OnAfterVaultLoaded()
    {
        _securityAlertsCount = 0;
        _lblSecurityStatus.Text = "🛡️ Сховище завантажено з диска";
        _lblSecurityStatus.ForeColor = Color.SeaGreen;
        LifecycleLogger.Log("[Partial Method] Виконано постобробку OnAfterVaultLoaded().");
    }

    private void SaveEncryptedVaultFile()
    {
        string masterPass = Microsoft.VisualBasic.Interaction.InputBox(
            "Введіть майстер-пароль для шифрування файлу (.zkv):", "Zero-Knowledge Збереження", "MyMasterPass2026!");
        if (string.IsNullOrWhiteSpace(masterPass)) return;

        using var sfd = new SaveFileDialog
        {
            Filter = "Zero-Knowledge Vault (*.zkv)|*.zkv",
            FileName = "my_secure_vault.zkv"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        _fileStorage.SaveVault(sfd.FileName, _rootVault, masterPass);
        MessageBox.Show("Файл успішно зашифровано та збережено!", "Zero-Knowledge");
    }

    private void LoadEncryptedVaultFile()
    {
        using var ofd = new OpenFileDialog { Filter = "Zero-Knowledge Vault (*.zkv)|*.zkv" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        string masterPass = Microsoft.VisualBasic.Interaction.InputBox(
            "Введіть майстер-пароль для розшифрування:", "Zero-Knowledge Відкриття", "");
        if (string.IsNullOrWhiteSpace(masterPass)) return;

        _rootVault = _fileStorage.LoadVault(ofd.FileName, masterPass);
        _selectedFolder = _rootVault;

        RebuildFolderTree();
        RefreshGrid();
        OnAfterVaultLoaded(); // Виклик partial-методу
    }
}