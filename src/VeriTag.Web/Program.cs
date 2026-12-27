using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using VeriTag.Web.Data;
using VeriTag.Web.Security;
using VeriTag.Web.Services;

var builder = WebApplication.CreateBuilder(args);

var securityOptions = SecurityOptions.Resolve(builder.Configuration, builder.Environment);
var connectionString = SecurityOptions.ResolveConnectionString(builder.Configuration, builder.Environment);

builder.Services.AddSingleton(securityOptions);
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton<PinHashService>();
builder.Services.AddSingleton<PrivacyService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<CodeGeneratorService>();

builder.Services.AddDbContext<VeriTagDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddHttpClient("OpenFoodFacts", client =>
{
    client.BaseAddress = new Uri("https://world.openfoodfacts.org/");
    client.Timeout = TimeSpan.FromSeconds(4);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("VeriTag-Web/1.0 (+https://veritag.local)");
});

builder.Services.AddScoped<DemoDataSeeder>();
builder.Services.AddScoped<PinThrottleService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<BarcodeLookupService>();
builder.Services.AddScoped<PublicVerificationService>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = securityOptions.JwtIssuer,
            ValidAudience = securityOptions.JwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(securityOptions.JwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "VeriTag API",
        Version = "v1",
        Description = "Hệ thống tem xác thực điện tử & truy xuất nguồn gốc sản phẩm (.NET 9 + SQL Server)."
    });

    var jwtScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT Bearer token (không cần tiền tố Bearer)."
    };

    c.AddSecurityDefinition("Bearer", jwtScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

var seedOnly = args.Contains("--seed-only", StringComparer.OrdinalIgnoreCase);

if (app.Environment.IsDevelopment() || seedOnly)
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();
    await seeder.SeedAsync();

    if (seedOnly)
    {
        return;
    }
}

// Forwarded headers cho reverse proxy / tunnel, KHÔNG ép HTTPS redirect cứng
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Rewrite đường dẫn ngắn /s/{maTem} về wwwroot/scan.html
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value;
    if (!string.IsNullOrEmpty(path) &&
        path.StartsWith("/s/", StringComparison.OrdinalIgnoreCase) &&
        path.Length > 3 &&
        !path.Contains('.'))
    {
        context.Request.Path = "/scan.html";
    }
    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
