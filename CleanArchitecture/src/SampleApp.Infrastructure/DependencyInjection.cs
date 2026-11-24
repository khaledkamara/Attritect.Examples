using ArchitectureEngine.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SampleApp.Infrastructure.Persistence;

namespace SampleApp.Infrastructure;

/// <summary>Registers the Infrastructure layer.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        return services;
    }

    /// <summary>
    /// Optional: tenant databases. Tenants with a dedicated connection get their own database; all others share
    /// <paramref name="shared"/>; global pages use <paramref name="host"/>. Each database is prepared on startup (demo).
    /// </summary>
    public static CrudEngineBuilder UseSampleTenantDatabases(
        this CrudEngineBuilder engine, string host, string shared, IReadOnlyDictionary<string, string> dedicated)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(dedicated);

        foreach (var connection in dedicated.Values.Append(host).Append(shared).Distinct())
        {
            using var db = DatabaseSetup.Open(connection);
            db.EnsureDatabase();
        }

        return engine.UseTenantDatabases<AppDbContext>((options, cs) => options.UseSqlite(cs), t =>
        {
            t.Host = host;
            t.Shared = shared;
            foreach (var (tenant, connection) in dedicated)
                t.Dedicated(tenant, connection);
        });
    }
}
