using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CMMC.Infrastructure.PostgreSql;

public static class DatabaseConfiguration
{
    public static bool UsePostgres(IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        var cloud = configuration["Deployment:Branch"] is not null || configuration["VERCEL"] == "1";
        return provider switch
        {
            "SqlServer" when !cloud => false,
            "PostgreSql" => true,
            _ => throw new InvalidOperationException("Proveedor de datos incompatible con el ambiente.")
        };
    }

    public static string ExpectedDatabase(string? branch) => branch switch
    {
        "dev" => "cmmcDB_DEV",
        "homo" => "cmmcDB_HOMO",
        "main" => "cmmcDB",
        _ => throw new InvalidOperationException("Rama de despliegue desconocida.")
    };

    public static string RuntimeConnection(IConfiguration configuration)
    {
        var branch = configuration["Deployment:Branch"];
        var connection = Parse(configuration.GetConnectionString("CmmcDatabase"));
        Validate(connection, branch, pooled: true);
        connection.MaxPoolSize = 5;
        connection.MinPoolSize = 0;
        return connection.ConnectionString;
    }

    internal static string MigrationConnection(string direct)
    {
        var connection = Parse(direct);
        Validate(connection, Environment.GetEnvironmentVariable("Deployment__Branch"), pooled: false);
        connection.Pooling = false;
        connection.CommandTimeout = 120;
        return connection.ConnectionString;
    }

    private static NpgsqlConnectionStringBuilder Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Falta la conexión PostgreSQL.");
        try
        {
            return new NpgsqlConnectionStringBuilder(value)
            {
                Timeout = 8,
                CommandTimeout = 15,
                IncludeErrorDetail = false,
                LogParameters = false
            };
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException("Configuración PostgreSQL inválida.");
        }
    }

    private static void Validate(NpgsqlConnectionStringBuilder connection, string? branch, bool pooled)
    {
        if (connection.Host is "localhost" or "127.0.0.1" or "::1" &&
            Environment.GetEnvironmentVariable("VERCEL") != "1" &&
            (branch is null || connection.Database == ExpectedDatabase(branch))) return;
        var host = connection.Host ?? "";
        if (connection.Database != ExpectedDatabase(branch) || !host.EndsWith(".neon.tech", StringComparison.Ordinal)
            || host.Contains(',') || host.Split('.')[0].EndsWith("-pooler", StringComparison.Ordinal) != pooled
            || connection.SslMode != SslMode.VerifyFull || string.IsNullOrEmpty(connection.Password)
            || string.IsNullOrWhiteSpace(connection.Username) || (connection.Username == "cmmc_api") != pooled)
        {
            throw new InvalidOperationException("Revisá el ambiente, rol, endpoint de Neon y la validación TLS.");
        }
    }
}
