using Microsoft.Extensions.Hosting;

namespace VeriTag.Web.Security;

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    public string JwtIssuer { get; set; } = "VeriTag.Web";
    public string JwtAudience { get; set; } = "VeriTag.Client";
    public int JwtExpiryMinutes { get; set; } = 120;
    public string JwtKey { get; set; } = string.Empty;
    public string HmacPepper { get; set; } = string.Empty;
    public string PhoneEncryptionKey { get; set; } = string.Empty;

    public static SecurityOptions Resolve(IConfiguration configuration, IHostEnvironment environment)
    {
        var options = new SecurityOptions();
        configuration.GetSection(SectionName).Bind(options);

        if (string.IsNullOrWhiteSpace(options.JwtKey))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("Security:JwtKey must be configured via environment variables or secret store.");
            }
            options.JwtKey = "VeriTag-DevOnly-Fallback-JwtKey-ChangeInUserSecrets-2026!";
        }

        if (string.IsNullOrWhiteSpace(options.HmacPepper))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("Security:HmacPepper must be configured via environment variables or secret store.");
            }
            options.HmacPepper = "VeriTag-DevOnly-Fallback-HmacPepper-ChangeInUserSecrets-2026!";
        }

        if (string.IsNullOrWhiteSpace(options.PhoneEncryptionKey))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("Security:PhoneEncryptionKey must be configured via environment variables or secret store.");
            }
            options.PhoneEncryptionKey = "VeriTag-DevOnly-Fallback-PhoneEncKey-ChangeInUserSecrets-2026!";
        }

        return options;
    }

    public static string ResolveConnectionString(IConfiguration configuration, IHostEnvironment environment)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connStr))
        {
            return connStr;
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured.");
        }

        return "Server=.\\SQLEXPRESS;Database=VeriTagDb;Trusted_Connection=True;TrustServerCertificate=True;";
    }
}
