using DbFirst.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DbFirst.Infrastructure;

/// <summary>Registers the Infrastructure layer.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<CatalogDbContext>(options => options.UseSqlite(connectionString));
        return services;
    }

    /// <summary>Demo only: creates the database from the SQL script when it has no tables yet.</summary>
    public static void EnsureDatabaseFromScript(this CatalogDbContext db, string scriptPath)
    {
        ArgumentNullException.ThrowIfNull(db);
        var hasTables = db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = 'Courses'")
            .AsEnumerable().First() > 0;
        if (!hasTables)
            db.Database.ExecuteSqlRaw(File.ReadAllText(scriptPath));
    }
}
