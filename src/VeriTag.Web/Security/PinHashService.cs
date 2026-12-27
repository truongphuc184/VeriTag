using System.Security.Cryptography;
using System.Text;

namespace VeriTag.Web.Security;

public sealed class PinHashService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;
    private readonly byte[] _pepperBytes;

    public PinHashService(SecurityOptions options)
    {
        _pepperBytes = Encoding.UTF8.GetBytes(options.HmacPepper);
    }

    public (string Salt, string Hash) HashPin(string pin)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pin);
        var normalized = pin.Trim();
        var saltBytes = RandomNumberGenerator.GetBytes(SaltSize);
        var hashBytes = DerivePinHash(normalized, saltBytes);
        return (Convert.ToBase64String(saltBytes), Convert.ToBase64String(hashBytes));
    }

    public bool VerifyPin(string pin, string storedSaltBase64, string storedHashBase64)
    {
        if (string.IsNullOrWhiteSpace(pin) || string.IsNullOrWhiteSpace(storedSaltBase64) || string.IsNullOrWhiteSpace(storedHashBase64))
        {
            return false;
        }

        byte[] saltBytes;
        byte[] expectedHashBytes;
        try
        {
            saltBytes = Convert.FromBase64String(storedSaltBase64);
            expectedHashBytes = Convert.FromBase64String(storedHashBase64);
        }
        catch (FormatException)
        {
            return false;
        }

        var actualHashBytes = DerivePinHash(pin.Trim(), saltBytes);
        return CryptographicOperations.FixedTimeEquals(actualHashBytes, expectedHashBytes);
    }

    private byte[] DerivePinHash(string pin, byte[] saltBytes)
    {
        var combinedSalt = new byte[saltBytes.Length + _pepperBytes.Length];
        Buffer.BlockCopy(saltBytes, 0, combinedSalt, 0, saltBytes.Length);
        Buffer.BlockCopy(_pepperBytes, 0, combinedSalt, saltBytes.Length, _pepperBytes.Length);

        return Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(pin),
            combinedSalt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);
    }
}
