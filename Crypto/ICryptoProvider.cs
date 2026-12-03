namespace ZeroKnowledgeVault.Crypto;

/// <summary>
/// Інтерфейс симетричного криптографічного провайдера (Open/Closed Principle).
/// </summary>
public interface ICryptoProvider
{
    string AlgorithmName { get; }
    byte[] Encrypt(byte[] plainBytes, SecureKey key);
    byte[] Decrypt(byte[] cipherBytes, SecureKey key);
}