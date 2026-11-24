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

        // Demo databases created before audit was added get its table here (real apps add a migration).
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS AuditEntries (
                Id INTEGER NOT NULL CONSTRAINT PK_AuditEntries PRIMARY KEY AUTOINCREMENT,
                Page TEXT NOT NULL, RowId TEXT NOT NULL, Action TEXT NOT NULL, TenantId TEXT NULL,
                UserId TEXT NULL, UserName TEXT NULL, At TEXT NOT NULL, Before TEXT NULL, After TEXT NULL);
            CREATE INDEX IF NOT EXISTS IX_AuditEntries_Page_RowId_Id ON AuditEntries (Page, RowId, Id);
            CREATE INDEX IF NOT EXISTS IX_AuditEntries_Page_Action_Id ON AuditEntries (Page, Action, Id);
            """);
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
