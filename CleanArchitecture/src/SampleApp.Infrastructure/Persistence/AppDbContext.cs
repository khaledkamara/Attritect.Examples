using Microsoft.EntityFrameworkCore;
using SampleApp.Domain.Cities;
using SampleApp.Domain.Nationalities;
using SampleApp.Domain.Packages;

namespace SampleApp.Infrastructure.Persistence;

/// <summary>The application's EF Core context.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Nationality> Nationalities => Set<Nationality>();

    public DbSet<City> Cities => Set<City>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<Package> Packages => Set<Package>();

    public DbSet<PackageCourse> PackageCourses => Set<PackageCourse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.AddAuditTrail();   // pro: who changed what, in the same database as the rows
        modelBuilder.AddCrudPermissions();   // roles, role permissions, user roles
        modelBuilder.ApplyCrudConventions(this);   // soft-delete filter, unique indexes ignore deleted rows (call last)
    }
}
