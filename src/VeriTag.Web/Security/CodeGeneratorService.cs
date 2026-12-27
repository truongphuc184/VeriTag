using System.Security.Cryptography;

namespace VeriTag.Web.Security;

public sealed class CodeGeneratorService
{
    // Base32-safe alphabet excluding ambiguous characters: 0, O, 1, I, L
    private const string SafeBase32Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public string GenerateTagCode() => $"VT{GenerateRandomSafeBase32(8)}";

    public string GenerateVoucherCode() => $"VTV{GenerateRandomSafeBase32(8)}";

    public string GeneratePin6() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public string GenerateTicketCode() => $"TK-{RandomNumberGenerator.GetInt32(1000, 10000)}";

    public string GenerateWarrantyRequestCode() => $"BH-{RandomNumberGenerator.GetInt32(1000, 10000)}";

    private static string GenerateRandomSafeBase32(int length)
    {
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = SafeBase32Alphabet[RandomNumberGenerator.GetInt32(SafeBase32Alphabet.Length)];
        }
        return new string(chars);
    }
}
