using System.Net;
using System.Security.Cryptography;
using System.Text;
using CMMC.Infrastructure.PostgreSql;
using Microsoft.AspNetCore.DataProtection;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Json;

namespace CMMC.API.Security;

internal static class CloudHosting
{
    public static bool DocumentationEnabled(bool localDevelopment, string? branch) =>
        branch == "dev" || (branch is null && localDevelopment);

    public static void ConfigureHosting(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        if (config["PORT"] is { } port)
        {
            if (!ushort.TryParse(port, out var number) || number == 0)
                throw new InvalidOperationException("PORT inválido.");
            builder.WebHost.ConfigureKestrel(server => server.ListenAnyIP(number));
        }

        if (!DatabaseConfiguration.UsePostgres(config)) return;
        var branch = config["Deployment:Branch"];
        if (branch is null && config["VERCEL"] != "1") return;
        var database = DatabaseConfiguration.ExpectedDatabase(branch);
        var environment = branch == "main" ? "production" : "preview";
        if (config["VERCEL_ENV"] != environment || config["VERCEL_GIT_COMMIT_REF"] != branch ||
            !builder.Environment.IsProduction() || config.GetConnectionString("CmmcDatabaseDirect") is not null ||
            config["Deployment:ProxySecret"]?.Length is not >= 32 ||
            string.IsNullOrWhiteSpace(config["Frontend:AllowedOrigins:0"]) ||
            string.IsNullOrWhiteSpace(config["Security:Jwt:Issuer"]) ||
            string.IsNullOrWhiteSpace(config["Security:Jwt:Audience"]) ||
            string.IsNullOrWhiteSpace(config["Security:Jwt:CertificateBase64"]))
            throw new InvalidOperationException("Configuración incompleta o ambiente incompatible.");

        builder.Logging.ClearProviders();
        builder.Services.AddSerilog((_, logger) => logger
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console(new JsonFormatter()));
        var protection = JwtTokens.LoadCertificate(config["Security:DataProtection:CertificateBase64"], true)
            ?? throw new InvalidOperationException("Falta el certificado de protección.");
        builder.Services.AddDataProtection().SetApplicationName($"CMMC.{database}")
            .PersistKeysToDbContext<PostgresContext>().ProtectKeysWithCertificate(protection);
    }

    public static void UseCloudProxy(this WebApplication app)
    {
        if (app.Configuration["Deployment:Branch"] is null) return;
        if (!app.Services.GetRequiredService<JwtTokens>().IsReady)
            throw new InvalidOperationException("Firma JWT no disponible.");
        var expected = Encoding.UTF8.GetBytes(app.Configuration["Deployment:ProxySecret"]!);
        app.Use(async (http, next) =>
        {
            if (!http.Request.Path.StartsWithSegments("/api"))
            {
                await next(http);
                return;
            }

            var headers = http.Request.Headers;
            var supplied = Encoding.UTF8.GetBytes(headers["X-CMMC-Proxy"].ToString());
            if (!CryptographicOperations.FixedTimeEquals(supplied, expected) ||
                !IPAddress.TryParse(headers["X-CMMC-Client-IP"].ToString(), out var client))
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            // The authenticated HTTPS gateway overwrites both headers on every request.
            headers.Remove("X-CMMC-Proxy");
            http.Connection.RemoteIpAddress = client;
            http.Request.Scheme = Uri.UriSchemeHttps;
            await next(http);
        });
    }

    public static void UseSharedAuthLimit(this WebApplication app)
    {
        if (!DatabaseConfiguration.UsePostgres(app.Configuration)) return;
        var limit = Math.Clamp(app.Configuration.GetValue("Security:AuthRequestsPerMinute", 25), 5, 200);
        app.UseWhen(http => http.Request.Path.StartsWithSegments("/api/auth"), pipeline =>
            pipeline.Use(async (http, next) =>
            {
                var db = http.RequestServices.GetRequiredService<PostgresContext>();
                var client = http.Connection.RemoteIpAddress?.ToString() ?? "local";
                if (await db.AllowRequestAsync(client, limit, http.RequestAborted))
                    await next(http);
                else
                    http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            }));
    }
}
