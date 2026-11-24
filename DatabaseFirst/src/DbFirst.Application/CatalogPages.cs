using System.ComponentModel.DataAnnotations;
using ArchitectureEngine.Abstractions;
using ArchitectureEngine.Core.Mapping;
using DbFirst.Domain.Entities;

namespace DbFirst.Application;

/// <summary>Marker for the engine's assembly scan.</summary>
public static class ApplicationAssembly
{
    public static System.Reflection.Assembly Assembly => typeof(ApplicationAssembly).Assembly;
}

// The page models are hand-written; the entities they point to were scaffolded from the database.
// Re-scaffolding never touches this file.

[CrudPage("courses", Entity = typeof(Course), Title = "Courses", ItemTitle = "Course", DefaultSort = "Name")]
public class CourseModel
{
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains, Case = TextCase.Insensitive), Field, Required, SafeText(100), Unique]
    public string Name { get; set; } = string.Empty;

    [Grid(Title = "Weeks", Sortable = true), Field, Range(1, 104)]
    public int DurationWeeks { get; set; }

    [Computed]
    public bool CanDelete { get; set; }
}

[CrudPage("packages", Entity = typeof(Package), Title = "Packages", ItemTitle = "Package", DefaultSort = "Name")]
public class PackageModel
{
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains, Case = TextCase.Insensitive), Field, Required, SafeText(100), Unique]
    public string Name { get; set; } = string.Empty;

    [Field(Type = FieldType.TextArea), SafeText(1000)]
    public string? Description { get; set; }

    [Grid(Title = "Courses"), Computed]
    public int CourseCount { get; set; }

    [Computed]
    public bool CanDelete { get; set; }
}

[CrudPage("package-courses", Entity = typeof(PackageCourse), Title = "Package courses", ItemTitle = "Package course")]
public class PackageCourseModel
{
    public int Id { get; set; }

    [Parent(typeof(PackageModel)), Field]
    public int PackageId { get; set; }

    [Lookup(typeof(CourseModel)), Field(Label = "Course"), Required]
    public int CourseId { get; set; }

    [Grid(Title = "Course", Sortable = true)]
    public string? CourseName { get; set; }

    [Grid(Sortable = true), Field, Range(1, 500)]
    public int Seats { get; set; }
}

public class CourseMapper : PageMapper<CourseModel, Course>
{
    public CourseMapper() => Compute(m => m.CanDelete, e => !e.PackageCourses.Any());
}

public class PackageMapper : PageMapper<PackageModel, Package>
{
    public PackageMapper()
    {
        Compute(m => m.CourseCount, e => e.PackageCourses.Count);
        Compute(m => m.CanDelete, e => !e.PackageCourses.Any());
    }
}
