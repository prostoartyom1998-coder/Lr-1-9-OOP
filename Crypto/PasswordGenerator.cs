using System.Security.Cryptography;

namespace ZeroKnowledgeVault.Crypto;

/// <summary>
/// Криптографічно стійкий генератор паролів на базі RandomNumberGenerator.
/// </summary>
public static class PasswordGenerator
{
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Digits = "0123456789";
    private const string Symbols = "!@#$%^&*()-_=+[]{}";

    public static string Generate(int length = 16, bool includeSymbols = true)
    {
        if (length < 8) length = 8;

        string alphabet = Lowercase + Uppercase + Digits + (includeSymbols ? Symbols : "");
        char[] password = new char[length];

        for (int i = 0; i < length; i++)
        {
            int idx = RandomNumberGenerator.GetInt32(alphabet.Length);
            password[i] = alphabet[idx];
        }

        return new string(password);
    }
}