using Microsoft.EntityFrameworkCore;

namespace CMMC.Infrastructure.SqlServer;

public sealed class CmmcDbContext(DbContextOptions<CmmcDbContext> options) : DbContext(options);
