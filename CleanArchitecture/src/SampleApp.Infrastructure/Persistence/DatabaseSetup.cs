using ArchitectureEngine.Permissions;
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

        // Demo databases created before soft delete was added get the Courses columns (real apps add a migration).
        var courseColumns = db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Courses')").ToList();
        if (!courseColumns.Contains("IsDeleted"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN IsDeleted INTEGER NOT NULL DEFAULT 0");
        if (!courseColumns.Contains("DeletedAt"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN DeletedAt TEXT NULL");
        // ... and the audit fields of IFullAudited.
        if (!courseColumns.Contains("CreatedAt"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'");
        if (!courseColumns.Contains("CreatedBy"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN CreatedBy TEXT NULL");
        if (!courseColumns.Contains("ModifiedAt"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN ModifiedAt TEXT NULL");
        if (!courseColumns.Contains("ModifiedBy"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN ModifiedBy TEXT NULL");
        if (!courseColumns.Contains("DeletedBy"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN DeletedBy TEXT NULL");
        if (!courseColumns.Contains("Level"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Courses ADD COLUMN Level INTEGER NOT NULL DEFAULT 1");
        var packageColumns = db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Packages')").ToList();
        if (!packageColumns.Contains("StartsOn"))
            db.Database.ExecuteSqlRaw("ALTER TABLE Packages ADD COLUMN StartsOn TEXT NULL");
        db.Database.ExecuteSqlRaw("DROP INDEX IF EXISTS IX_Courses_TenantId_Name");
        db.Database.ExecuteSqlRaw("CREATE UNIQUE INDEX IX_Courses_TenantId_Name ON Courses (TenantId, Name) WHERE IsDeleted = 0");

        // Demo databases created before audit was added get its table here (real apps add a migration).
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS AuditEntries (
                Id INTEGER NOT NULL CONSTRAINT PK_AuditEntries PRIMARY KEY AUTOINCREMENT,
                Page TEXT NOT NULL, RowId TEXT NOT NULL, Action TEXT NOT NULL, TenantId TEXT NULL,
                UserId TEXT NULL, UserName TEXT NULL, At TEXT NOT NULL, Before TEXT NULL, After TEXT NULL);
            CREATE INDEX IF NOT EXISTS IX_AuditEntries_Page_RowId_Id ON AuditEntries (Page, RowId, Id);
            CREATE INDEX IF NOT EXISTS IX_AuditEntries_Page_Action_Id ON AuditEntries (Page, Action, Id);
            """);
        // ... and the role tables (real apps add a migration).
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS CrudRoles (
                Id INTEGER NOT NULL CONSTRAINT PK_CrudRoles PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Description TEXT NULL);
            CREATE UNIQUE INDEX IF NOT EXISTS IX_CrudRoles_Name ON CrudRoles (Name);
            CREATE TABLE IF NOT EXISTS CrudRolePermissions (
                Id INTEGER NOT NULL CONSTRAINT PK_CrudRolePermissions PRIMARY KEY AUTOINCREMENT,
                RoleId INTEGER NOT NULL REFERENCES CrudRoles (Id) ON DELETE RESTRICT, Permission TEXT NOT NULL);
            CREATE UNIQUE INDEX IF NOT EXISTS IX_CrudRolePermissions_RoleId_Permission ON CrudRolePermissions (RoleId, Permission);
            CREATE TABLE IF NOT EXISTS CrudUserRoles (
                Id INTEGER NOT NULL CONSTRAINT PK_CrudUserRoles PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL,
                RoleId INTEGER NOT NULL REFERENCES CrudRoles (Id) ON DELETE RESTRICT, Tenant TEXT NULL);
            CREATE UNIQUE INDEX IF NOT EXISTS IX_CrudUserRoles_UserId_RoleId_Tenant ON CrudUserRoles (UserId, RoleId, Tenant);
            """);
        SeedRoles(db);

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

    /// <summary>Demo role: "Clerk" may view cities and manage courses; carol is a clerk in tenant 1 (no permission claims).</summary>
    private static void SeedRoles(AppDbContext db)
    {
        if (db.Set<CrudRole>().Any()) return;
        var clerk = new CrudRole
        {
            Name = "Clerk",
            Description = "Views cities, manages courses",
            Permissions = [new CrudRolePermission { Permission = "crud:cities:view" }, new CrudRolePermission { Permission = "crud:courses:*" }],
        };
        db.Set<CrudRole>().Add(clerk);
        db.SaveChanges();
        db.Set<CrudUserRole>().Add(new CrudUserRole { UserId = "carol", RoleId = clerk.Id, Tenant = "1" });
        db.SaveChanges();
    }

    /// <summary>Opens a context on a connection string (used to prepare each tenant database).</summary>
    public static AppDbContext Open(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);
}
