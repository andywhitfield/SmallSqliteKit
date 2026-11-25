using Microsoft.EntityFrameworkCore;
using SmallSqliteKit.Service.Models;

namespace SmallSqliteKit.Service.Data;

public class SqliteDataContext(
    ILogger<SqliteDataContext> logger,
    IConfiguration configuration)
    : DbContext
{
    public DbSet<Config> Configs { get; set; }

    public DbSet<DatabaseBackup> DatabaseBackups { get; set; }

    public DbSet<BackupAudit> BackupAudits { get; set; }

    public DbSet<ServiceOfflineWatcher> ServiceOfflineWatchers { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var dbDataSource = configuration.GetConnectionString("SmallSqliteKit");
        logger.LogDebug("Using DB connection: {DbDataSource}", dbDataSource);
        optionsBuilder.UseSqlite(dbDataSource);
    }
}
