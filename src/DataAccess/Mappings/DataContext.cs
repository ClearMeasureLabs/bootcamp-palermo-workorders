using ClearMeasure.Bootcamp.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClearMeasure.Bootcamp.DataAccess.Mappings;

public class DataContext : DbContext
{
    private readonly IDatabaseConfiguration _config;
    private readonly bool _enableSensitiveDataLogging;

    public DataContext(IDatabaseConfiguration config, bool enableSensitiveDataLogging = false, ILogger<DataContext>? logger = null)
    {
        _config = config;
        _enableSensitiveDataLogging = enableSensitiveDataLogging;
        logger?.LogDebug("DataContext initialized");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // S3: Only enable sensitive data logging when explicitly enabled (Development environment) to prevent PII leakage
        if (_enableSensitiveDataLogging)
        {
            optionsBuilder.EnableSensitiveDataLogging();
        }

        var connectionString = _config.GetConnectionString();
        if (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
        {
            optionsBuilder.UseSqlite(connectionString);
        }
        else
        {
            optionsBuilder.UseSqlServer(connectionString);
        }

        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        new WorkOrderMap().Map(modelBuilder);
        new EmployeeMap().Map(modelBuilder);
        new RoleMap().Map(modelBuilder);
        new WorkOrderAttachmentMap().Map(modelBuilder);
    }

    public sealed override string ToString()
    {
        return $"{base.ToString()}-{GetHashCode()}";
    }
}