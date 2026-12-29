using CMMC.Infrastructure.SqlServer;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CMMC.Infrastructure.PostgreSql;

public sealed class PostgresContext(DbContextOptions<PostgresContext> options)
    : CmmcDbContext(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<AuthWindow>().HasKey(x => x.Client);
        builder.Entity<AuthWindow>().Property(x => x.Client).HasMaxLength(48);
        builder.Entity<AuthWindow>().HasIndex(x => x.Minute);
    }

    public async Task<bool> AllowRequestAsync(string client, int limit, CancellationToken ct)
    {
        // One atomic decision per client, using the database clock across all replicas.
        var accepted = await Database.ExecuteSqlAsync($"""
            INSERT INTO "AuthWindow" AS w ("Client", "Minute", "Requests")
            VALUES ({client}, floor(extract(epoch from statement_timestamp()) / 60)::bigint, 1)
            ON CONFLICT ("Client") DO UPDATE SET
                "Minute" = EXCLUDED."Minute",
                "Requests" = CASE WHEN w."Minute" = EXCLUDED."Minute" THEN w."Requests" + 1 ELSE 1 END
            WHERE w."Minute" <> EXCLUDED."Minute" OR w."Requests" < {limit}
            """, ct);
        if (System.Security.Cryptography.RandomNumberGenerator.GetInt32(100) == 0)
        {
            await Database.ExecuteSqlRawAsync("""
                DELETE FROM "AuthWindow" WHERE "Minute" < floor(extract(epoch from now()) / 60) - 2
                """, ct);
        }
        return accepted == 1;
    }

    internal sealed record AuthWindow(string Client, long Minute, int Requests);
}

public sealed class PostgresDesignFactory : IDesignTimeDbContextFactory<PostgresContext>
{
    public PostgresContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PostgresContext>();
        var direct = Environment.GetEnvironmentVariable("ConnectionStrings__CmmcDatabaseDirect");
        if (direct is null) options.UseNpgsql();
        else options.UseNpgsql(DatabaseConfiguration.MigrationConnection(direct));
        return new PostgresContext(options.Options);
    }
}
