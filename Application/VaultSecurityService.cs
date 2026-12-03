using System.Diagnostics;
using ZeroKnowledgeVault.Domain;
using ZeroKnowledgeVault.Domain.Interfaces;

namespace ZeroKnowledgeVault.Application;

// 1. Делегат для вибору методу форматування під час виконання (Strategy)
public delegate string VaultNodeFormatter(VaultNode node, bool revealSecret);

// 2. Делегат зворотного виклику (Callback) після завершення перевірки дерева
public delegate void AuditCompletedCallback(int totalChecked, int issuesFound, TimeSpan elapsed);

// 3. Багатоадресний делегат-спостерігач (Multicast Observer)
public delegate void SecurityTelemetryHandler(string severity, string message);

// 4. Делегат для оголошення подій (Event Handler)
public delegate void VaultNodeEventHandler(object sender, VaultNodeEventArgs e);

/// <summary>
/// Аргументи події, що виникає під час змін у структурі сховища або виявлення загрози безпеки.
/// </summary>
public sealed class VaultNodeEventArgs : EventArgs
{
    public VaultNode Node { get; }
    public string ActionName { get; }
    public DateTime Timestamp { get; }

    public VaultNodeEventArgs(VaultNode node, string actionName)
    {
        Node = node;
        ActionName = actionName;
        Timestamp = DateTime.Now;
    }
}

/// <summary>
/// Сервіс безпеки та аудиту ієрархії сховища, побудований на делегатах та подіях.
/// </summary>
public class VaultSecurityService
{
    // Поле багатоадресного делегата-спостерігача (можна підписати кілька методів через +=)
    public SecurityTelemetryHandler? TelemetryObservers;

    // Події (events) згідно з 5-кроковим алгоритмом з методички
    public event VaultNodeEventHandler? OnVaultStructureChanged;
    public event VaultNodeEventHandler? OnSecurityThreatDetected;

    /// <summary>
    /// Генерує подію зміни структури сховища та перевіряє новий вузол на вразливості.
    /// </summary>
    public void NotifyNodeAdded(VaultNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        // 1. Сповіщаємо спостерігачів через Multicast Delegate
        TelemetryObservers?.Invoke("INFO", $"Вузол '{node.Title}' ({node.GetCategory()}) додано до дерева.");

        // 2. Генеруємо подію зміни структури
        OnVaultStructureChanged?.Invoke(this, new VaultNodeEventArgs(node, "Додавання вузла"));

        // 3. Перевірка безпеки: якщо пароль слабкий або запис прострочений — генеруємо подію загрози
        if (node is PasswordEntry pwd && pwd.StrengthScore < 65)
        {
            TelemetryObservers?.Invoke("WARNING", $"Слабкий пароль у записі '{pwd.Title}' ({pwd.StrengthScore}/100)!");
            OnSecurityThreatDetected?.Invoke(this, new VaultNodeEventArgs(pwd, $"Слабкий пароль ({pwd.StrengthScore}/100)"));
        }
        else if (node is IExpirable exp && exp.IsExpired())
        {
            TelemetryObservers?.Invoke("ALERT", $"Прострочений запис '{node.Title}'!");
            OnSecurityThreatDetected?.Invoke(this, new VaultNodeEventArgs(node, "Строк дії запису вичерпано"));
        }
    }

    public void NotifyNodeRemoved(VaultNode node)
    {
        TelemetryObservers?.Invoke("INFO", $"Вузол '{node.Title}' видалено з дерева.");
        OnVaultStructureChanged?.Invoke(this, new VaultNodeEventArgs(node, "Видалення вузла"));
    }

    /// <summary>
    /// Виконує рекурсивний аудит папки за допомогою ітератора з ЛР №5
    /// і повідомляє результат через делегат зворотного виклику (Callback).
    /// </summary>
    public void RunTreeAudit(VaultFolder rootFolder, AuditCompletedCallback? onCompleted)
    {
        var sw = Stopwatch.StartNew();
        int totalChecked = 0;
        int issuesFound = 0;

        rootFolder.ForEach(node =>
        {
            if (node is not VaultItem item) return;
            totalChecked++;

            bool hasIssue = false;
            if (item is IExpirable exp && exp.IsExpired())
            {
                hasIssue = true;
                OnSecurityThreatDetected?.Invoke(this, new VaultNodeEventArgs(item, "Аудит: запис прострочено"));
            }
            if (item is PasswordEntry pwd && pwd.StrengthScore < 70)
            {
                hasIssue = true;
                OnSecurityThreatDetected?.Invoke(this, new VaultNodeEventArgs(item, $"Аудит: слабкий пароль ({pwd.StrengthScore}/100)"));
            }

            if (hasIssue) issuesFound++;
        });

        sw.Stop();
        TelemetryObservers?.Invoke("AUDIT", $"Перевірено записів: {totalChecked}, знайдено проблем: {issuesFound}.");

        // Виклик Callback-делегата після завершення роботи методу
        onCompleted?.Invoke(totalChecked, issuesFound, sw.Elapsed);
    }

    // ===== Методи-стратегії для делегата VaultNodeFormatter =====

    public static string CompactFormat(VaultNode node, bool revealSecret) =>
        $"{node.Title} — {node.GetPrimaryTarget()}";

    public static string FullVerboseFormat(VaultNode node, bool revealSecret) =>
        node.Show(revealSecret);

    public static string SecurityAuditFormat(VaultNode node, bool revealSecret)
    {
        string status = "✅ OK";
        if (node is IExpirable exp && exp.IsExpired())
            status = "❌ ПРОСТРОЧЕНО";
        else if (node is PasswordEntry pwd && pwd.StrengthScore < 70)
            status = $"⚠️ СЛАБКИЙ ({pwd.StrengthScore}/100)";
        else if (node is PasswordEntry strongPwd)
            status = $"🛡️ НАДІЙНИЙ ({strongPwd.StrengthScore}/100)";

        return $"{status} | {node.Show(revealSecret)}";
    }
}