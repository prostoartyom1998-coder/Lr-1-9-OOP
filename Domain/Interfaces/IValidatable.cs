namespace ZeroKnowledgeVault.Domain.Interfaces;

/// <summary>
/// Інтерфейс самовалідації об'єкта перед збереженням у сховище.
/// </summary>
public interface IValidatable
{
    bool Validate(out string errorMessage);
}