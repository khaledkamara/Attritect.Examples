using Microsoft.EntityFrameworkCore;
using SampleApp.Domain.Nationalities;

namespace SampleApp.Infrastructure.Persistence;

/// <summary>The application's EF Core context.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Nationality> Nationalities => Set<Nationality>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
