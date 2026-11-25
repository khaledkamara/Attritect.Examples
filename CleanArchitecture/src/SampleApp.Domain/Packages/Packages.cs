using ArchitectureEngine.Contracts;

namespace SampleApp.Domain.Packages;

/// <summary>
/// A course that can be offered in packages. Tenant-owned. Fully audited with soft delete: the engine fills
/// created/modified/deleted at and by, and deleting marks the row instead of removing it.
/// </summary>
public class Course : IFullAudited
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationWeeks { get; set; }
    public CourseLevel Level { get; set; } = CourseLevel.Beginner;
    public List<PackageCourse> PackageCourses { get; set; } = [];

    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
}

/// <summary>How advanced a course is. Stored as a number; the UI shows a drop-down with the (translated) names.</summary>
public enum CourseLevel
{
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3,
}

/// <summary>A package of courses. Tenant-owned.</summary>
public class Package
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? StartsOn { get; set; }
    public List<PackageCourse> Courses { get; set; } = [];
}

/// <summary>A course inside a package (the detail rows of a package).</summary>
public class PackageCourse
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int PackageId { get; set; }
    public Package Package { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int Seats { get; set; }
}
