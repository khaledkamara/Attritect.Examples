using System.ComponentModel.DataAnnotations;
using ArchitectureEngine.Abstractions;
using ArchitectureEngine.Core.Mapping;
using SampleApp.Domain.Packages;

namespace SampleApp.Application.Packages;

/// <summary>Courses: a plain page, also used as a lookup by package courses.</summary>
[CrudPage("courses", Entity = typeof(Course), Title = "Courses", ItemTitle = "Course", Group = "Catalog", DefaultSort = "Name")]
public class CourseModel
{
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains, Case = TextCase.Insensitive), Field]
    [Required, SafeText(100), Unique]
    public string Name { get; set; } = string.Empty;

    [Grid(Title = "Weeks", Sortable = true), Search(Op.Between), Field(Label = "Duration (weeks)")]
    [Range(1, 104)]
    public int DurationWeeks { get; set; }

    [Grid, Search(Op.Eq), Field]
    public CourseLevel Level { get; set; } = CourseLevel.Beginner;

    [Grid(Title = "Created by")]
    public string? CreatedBy { get; set; }

    [Grid(Title = "Last changed", Sortable = true)]
    public DateTime? ModifiedAt { get; set; }

    /// <summary>Can't delete a course that's in a package (computed in SQL).</summary>
    [Computed]
    public bool CanDelete { get; set; }
}

/// <summary>Packages: the master page. Its children (package courses) appear in the schema automatically.</summary>
[CrudPage("packages", Entity = typeof(Package), Title = "Packages", ItemTitle = "Package", Group = "Catalog", DefaultSort = "Name")]
public class PackageModel
{
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains, Case = TextCase.Insensitive), Field]
    [Required, SafeText(100), Unique]
    public string Name { get; set; } = string.Empty;

    [Field(Type = FieldType.TextArea), SafeText(1000)]
    public string? Description { get; set; }

    /// <summary>A date field: in Arabic the form and the search use the Hijri date picker.</summary>
    [Grid(Sortable = true), Search(Op.Between), Field(Label = "Starts on")]
    public DateOnly? StartsOn { get; set; }

    [Grid(Title = "Courses"), Computed]
    public int CourseCount { get; set; }

    [Computed]
    public bool CanDelete { get; set; }
}

/// <summary>Package courses: the detail page. Always listed for one package; the course comes from a lookup.</summary>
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

/// <summary>Computed columns for courses (SQL).</summary>
public class CourseMapper : PageMapper<CourseModel, Course>
{
    public CourseMapper() => Compute(m => m.CanDelete, e => !e.PackageCourses.Any());
}

/// <summary>Computed columns for packages (SQL).</summary>
public class PackageMapper : PageMapper<PackageModel, Package>
{
    public PackageMapper()
    {
        Compute(m => m.CourseCount, e => e.Courses.Count);
        Compute(m => m.CanDelete, e => !e.Courses.Any());
    }
}
