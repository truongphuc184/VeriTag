using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using VeriTag.Web.Entities;

namespace VeriTag.Web.Security;

public sealed class TokenService
{
    private const string VerificationPurpose = "PIN_VERIFICATION";
    private readonly SecurityOptions _options;

    public TokenService(SecurityOptions options)
    {
        _options = options;
    }

    public string CreateAccessToken(TaiKhoan account, DoiTac? partner = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(ClaimTypes.Name, account.HoTen),
            new(ClaimTypes.Role, account.VaiTro)
        };

        if (partner is not null)
        {
            claims.Add(new Claim("doi_tac_id", partner.Id.ToString()));
            claims.Add(new Claim("loai_doi_tac", partner.LoaiDoiTac));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.JwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.JwtIssuer,
            audience: _options.JwtAudience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(_options.JwtExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string CreateVerificationToken(int temId, string maTem, int expiryMinutes = 15)
    {
        var claims = new List<Claim>
        {
            new("purpose", VerificationPurpose),
            new("tem_id", temId.ToString()),
            new("ma_tem", maTem)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.JwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.JwtIssuer,
            audience: _options.JwtAudience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public (int TemId, string MaTem)? ValidateVerificationToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _options.JwtIssuer,
            ValidAudience = _options.JwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.JwtKey)),
            ClockSkew = TimeSpan.FromSeconds(15)
        };

        try
        {
            var principal = handler.ValidateToken(token, parameters, out _);
            var purpose = principal.FindFirst("purpose")?.Value;
            var temIdStr = principal.FindFirst("tem_id")?.Value;
            var maTem = principal.FindFirst("ma_tem")?.Value;

            if (purpose != VerificationPurpose ||
                !int.TryParse(temIdStr, out var temId) ||
                string.IsNullOrWhiteSpace(maTem))
            {
                return null;
            }

            return (temId, maTem);
        }
        catch
        {
            return null;
        }
    }
}
