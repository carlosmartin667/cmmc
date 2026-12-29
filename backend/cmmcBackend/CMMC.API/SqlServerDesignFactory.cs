using CMMC.Infrastructure.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CMMC.API;

public sealed class SqlServerDesignFactory : IDesignTimeDbContextFactory<CmmcDbContext>
{
    public CmmcDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<SqlServerDesignFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();
        var options = new DbContextOptionsBuilder<CmmcDbContext>()
            .UseSqlServer(configuration.GetConnectionString("CmmcDatabase"));
        return new CmmcDbContext(options.Options);
    }
}
