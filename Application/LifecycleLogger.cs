namespace ZeroKnowledgeVault.Application;

/// <summary>
/// Потокобезпечний логер життєвого циклу об'єктів для демонстрації викликів конструкторів і фіналізаторів.
/// </summary>
public static class LifecycleLogger
{
    public static event Action<string>? OnLogAdded;

    public static void Log(string message)
    {
        string formatted = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        OnLogAdded?.Invoke(formatted);
    }
}