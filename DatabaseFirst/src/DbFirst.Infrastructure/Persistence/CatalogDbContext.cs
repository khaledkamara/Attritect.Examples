using System;
using System.Collections.Generic;
using DbFirst.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DbFirst.Infrastructure.Persistence;

public partial class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Course> Courses { get; set; }

    public virtual DbSet<Package> Packages { get; set; }

    public virtual DbSet<PackageCourse> PackageCourses { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasIndex(e => e.Name, "IX_Courses_Name").IsUnique();
        });

        modelBuilder.Entity<Package>(entity =>
        {
            entity.HasIndex(e => e.Name, "IX_Packages_Name").IsUnique();
        });

        modelBuilder.Entity<PackageCourse>(entity =>
        {
            entity.HasIndex(e => new { e.PackageId, e.CourseId }, "IX_PackageCourses_PackageId_CourseId").IsUnique();

            entity.HasOne(d => d.Course).WithMany(p => p.PackageCourses)
                .HasForeignKey(d => d.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Package).WithMany(p => p.PackageCourses)
                .HasForeignKey(d => d.PackageId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
