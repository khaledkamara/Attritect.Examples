using Microsoft.EntityFrameworkCore;

namespace SampleApp.Infrastructure.Persistence;

/// <summary>Demo database setup. Real apps use migrations (the view would be a migration too).</summary>
public static class DatabaseSetup
{
    /// <summary>Creates the tables and the read-model views if missing.</summary>
    public static void EnsureDatabase(this AppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        db.Database.EnsureCreated(); // tables only: EnsureCreated skips views
        db.Database.ExecuteSqlRaw("""
            CREATE VIEW IF NOT EXISTS PackageOverview AS
            SELECT p.Id, p.TenantId, p.Name,
                   COUNT(pc.Id) AS CourseCount,
                   COALESCE(SUM(pc.Seats), 0) AS TotalSeats
            FROM Packages p
            LEFT JOIN PackageCourses pc ON pc.PackageId = p.Id
            GROUP BY p.Id, p.TenantId, p.Name
            """);
    }

    /// <summary>Opens a context on a connection string (used to prepare each tenant database).</summary>
    public static AppDbContext Open(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);
}
