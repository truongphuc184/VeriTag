using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace VeriTag.Web.Security;

public static class TotpHelper
{
    private const string Base32Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static bool VerifyOtp(string? secret, string? otpCode, DateTimeOffset? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(otpCode))
        {
            return false;
        }

        var normalizedCode = otpCode.Trim();
        if (normalizedCode.Length != 6 || !normalizedCode.All(char.IsDigit))
        {
            return false;
        }

        var keyBytes = TryDecodeBase32(secret.Trim()) ?? Encoding.UTF8.GetBytes(secret.Trim());
        var timestamp = (utcNow ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        var currentStep = timestamp / 30;
        var inputBytes = Encoding.ASCII.GetBytes(normalizedCode);

        for (long offset = -1; offset <= 1; offset++)
        {
            var expected = ComputeTotp(keyBytes, currentStep + offset);
            var expectedBytes = Encoding.ASCII.GetBytes(expected);
            if (CryptographicOperations.FixedTimeEquals(inputBytes, expectedBytes))
            {
                return true;
            }
        }

        return false;
    }

    public static string ComputeTotp(byte[] keyBytes, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        var hash = HMACSHA1.HashData(keyBytes, counter);
        var offset = hash[^1] & 0x0F;
        var binary =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);
        var otp = binary % 1_000_000;
        return otp.ToString("D6");
    }

    private static byte[]? TryDecodeBase32(string base32)
    {
        var cleaned = base32.TrimEnd('=').Replace(" ", string.Empty).ToUpperInvariant();
        if (cleaned.Length == 0)
        {
            return null;
        }

        var output = new List<byte>(cleaned.Length * 5 / 8);
        var bitBuffer = 0;
        var bitsInBuffer = 0;

        foreach (var ch in cleaned)
        {
            var idx = Base32Chars.IndexOf(ch);
            if (idx < 0)
            {
                return null;
            }

            bitBuffer = (bitBuffer << 5) | idx;
            bitsInBuffer += 5;

            if (bitsInBuffer >= 8)
            {
                bitsInBuffer -= 8;
                output.Add((byte)((bitBuffer >> bitsInBuffer) & 0xFF));
            }
        }

        return output.ToArray();
    }
}
