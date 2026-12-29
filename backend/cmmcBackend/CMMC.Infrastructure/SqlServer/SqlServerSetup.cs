using CMMC.Application;
using CMMC.Infrastructure.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CMMC.Infrastructure.SqlServer;

public static class SqlServerSetup
{
    public static IServiceCollection AddCmmcDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CmmcDatabase");

        if (DatabaseConfiguration.UsePostgres(configuration))
        {
            var runtime = DatabaseConfiguration.RuntimeConnection(configuration);
            services.AddDbContext<PostgresContext>(options => options.UseNpgsql(runtime));
            services.AddScoped<CmmcDbContext>(provider => provider.GetRequiredService<PostgresContext>());
        }
        else
        {
            services.AddDbContext<CmmcDbContext>(options => options.UseSqlServer(connectionString));
        }
        services.AddScoped<IDatabaseConnectivity, SqlServerConnectivity>();

        return services;
    }
}
