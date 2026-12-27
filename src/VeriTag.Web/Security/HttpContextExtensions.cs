using System.Security.Claims;

namespace VeriTag.Web.Security;

public static class HttpContextExtensions
{
    public static string GetClientIp(this HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString();
        return string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip;
    }

    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : null;
    }

    public static string? GetUserRole(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.Role);
    }

    public static int? GetPartnerId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("doi_tac_id");
        return int.TryParse(raw, out var id) ? id : null;
    }

    public static string? GetPartnerType(this ClaimsPrincipal user)
    {
        return user.FindFirstValue("loai_doi_tac");
    }
}
