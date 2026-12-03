using System.Security.Cryptography;

namespace ZeroKnowledgeVault.Crypto;

/// <summary>
/// Реалізація автентифікованого шифрування AES-256-GCM (стандартна бібліотека .NET).
/// Формат пакету: [12 байт Nonce] + [16 байт Authentication Tag] + [Зашифровані дані].
/// </summary>
public sealed class AesGcmCryptoProvider : ICryptoProvider
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public string AlgorithmName => "AES-256-GCM (AEAD)";

    public byte[] Encrypt(byte[] plainBytes, SecureKey key)
    {
        ArgumentNullException.ThrowIfNull(plainBytes);
        ArgumentNullException.ThrowIfNull(key);

        byte[] rawKey = key.ExposeKeyCopy();
        try
        {
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
            byte[] tag = new byte[TagSize];
            byte[] cipherText = new byte[plainBytes.Length];

            using var aesGcm = new AesGcm(rawKey, TagSize);
            aesGcm.Encrypt(nonce, plainBytes, cipherText, tag);

            byte[] result = new byte[NonceSize + TagSize + cipherText.Length];
            Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
            Buffer.BlockCopy(tag, 0, result, NonceSize, TagSize);
            Buffer.BlockCopy(cipherText, 0, result, NonceSize + TagSize, cipherText.Length);

            return result;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(rawKey);
        }
    }

    public byte[] Decrypt(byte[] cipherBytes, SecureKey key)
    {
        ArgumentNullException.ThrowIfNull(cipherBytes);
        ArgumentNullException.ThrowIfNull(key);

        if (cipherBytes.Length < NonceSize + TagSize)
            throw new CryptographicException("Пошкоджений зашифрований блок даних.");

        byte[] rawKey = key.ExposeKeyCopy();
        try
        {
            byte[] nonce = new byte[NonceSize];
            byte[] tag = new byte[TagSize];
            int cipherLength = cipherBytes.Length - NonceSize - TagSize;
            byte[] cipherText = new byte[cipherLength];
            byte[] plainText = new byte[cipherLength];

            Buffer.BlockCopy(cipherBytes, 0, nonce, 0, NonceSize);
            Buffer.BlockCopy(cipherBytes, NonceSize, tag, 0, TagSize);
            Buffer.BlockCopy(cipherBytes, NonceSize + TagSize, cipherText, 0, cipherLength);

            using var aesGcm = new AesGcm(rawKey, TagSize);
            aesGcm.Decrypt(nonce, cipherText, tag, plainText);

            return plainText;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(rawKey);
        }
    }
}