using System.Security.Cryptography;
using System.Text;

namespace VeriTag.Web.Security;

public sealed class PrivacyService
{
    private readonly byte[] _hmacPepperBytes;
    private readonly byte[] _aesKeyBytes;

    public PrivacyService(SecurityOptions options)
    {
        _hmacPepperBytes = Encoding.UTF8.GetBytes(options.HmacPepper);
        _aesKeyBytes = SHA256.HashData(Encoding.UTF8.GetBytes(options.PhoneEncryptionKey));
    }

    public string HashIp(string? ipAddress)
    {
        var normalized = string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim();
        return ComputeHmacHex(normalized);
    }

    public string ComputeDeviceHash(string ipHash, string? userAgent)
    {
        var normalizedUa = string.IsNullOrWhiteSpace(userAgent) ? "unknown" : userAgent.Trim();
        return ComputeHmacHex($"{ipHash}|{normalizedUa}");
    }

    public decimal? RoundGps(decimal? coordinate)
    {
        if (!coordinate.HasValue)
        {
            return null;
        }

        return Math.Round(coordinate.Value, 2, MidpointRounding.AwayFromZero);
    }

    public string MaskPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length < 7)
        {
            return "****";
        }

        var prefix = digits[..3];
        var suffix = digits[^3..];
        return $"{prefix}****{suffix}";
    }

    public string GetPhoneLast4(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return "0000";
        }

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length >= 4)
        {
            return digits[^4..];
        }

        return digits.PadLeft(4, '0');
    }

    public string EncryptPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var plaintext = Encoding.UTF8.GetBytes(phone.Trim());
        var nonce = RandomNumberGenerator.GetBytes(12);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(_aesKeyBytes, 16);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        var combined = new byte[nonce.Length + tag.Length + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, combined, nonce.Length, tag.Length);
        Buffer.BlockCopy(ciphertext, 0, combined, nonce.Length + tag.Length, ciphertext.Length);

        return Convert.ToBase64String(combined);
    }

    public string DecryptPhone(string? encryptedBase64)
    {
        if (string.IsNullOrWhiteSpace(encryptedBase64))
        {
            return string.Empty;
        }

        var combined = Convert.FromBase64String(encryptedBase64);
        if (combined.Length < 28)
        {
            throw new CryptographicException("Invalid encrypted phone payload.");
        }

        var nonce = combined[..12];
        var tag = combined[12..28];
        var ciphertext = combined[28..];
        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(_aesKeyBytes, 16);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
    }

    private string ComputeHmacHex(string value)
    {
        var hash = HMACSHA256.HashData(_hmacPepperBytes, Encoding.UTF8.GetBytes(value));
        return Convert.ToHexStringLower(hash);
    }
}
