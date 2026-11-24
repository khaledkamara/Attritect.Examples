using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleApp.Domain.Packages;

namespace SampleApp.Infrastructure.Persistence.Configurations;

internal sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(c => new { c.TenantId, c.Name }).IsUnique().HasFilter("IsDeleted = 0");   // soft delete: deleted courses free their name
    }
}

internal sealed class PackageConfiguration : IEntityTypeConfiguration<Package>
{
    public void Configure(EntityTypeBuilder<Package> builder)
    {
        builder.Property(p => p.Name).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.HasIndex(p => new { p.TenantId, p.Name }).IsUnique();
    }
}

internal sealed class PackageCourseConfiguration : IEntityTypeConfiguration<PackageCourse>
{
    public void Configure(EntityTypeBuilder<PackageCourse> builder)
    {
        builder.HasOne(pc => pc.Package).WithMany(p => p.Courses).HasForeignKey(pc => pc.PackageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(pc => pc.Course).WithMany(c => c.PackageCourses).HasForeignKey(pc => pc.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(pc => new { pc.PackageId, pc.CourseId }).IsUnique(); // a course appears once per package
    }
}
