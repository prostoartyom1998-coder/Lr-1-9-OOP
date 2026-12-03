namespace ZeroKnowledgeVault.Domain.Interfaces;

/// <summary>
/// Інтерфейс для сутностей сховища, які мають обмежений строк дії.
/// </summary>
public interface IExpirable
{
    DateTime? ExpiresAt { get; set; }
    bool IsExpired();
    int? GetDaysRemaining();
}