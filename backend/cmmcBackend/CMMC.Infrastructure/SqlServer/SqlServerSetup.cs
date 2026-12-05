using CMMC.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CMMC.Infrastructure.SqlServer;

public static class SqlServerSetup
{
    public static IServiceCollection AddCmmcSqlServer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CmmcDatabase");

        services.AddDbContext<CmmcDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(CmmcDbContext).Assembly.GetName().Name)));
        services.AddScoped<IDatabaseConnectivity, SqlServerConnectivity>();

        return services;
    }
}
