using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using VeriTag.Web.Entities;

namespace VeriTag.Web.Security;

public sealed class TokenService
{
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
}
