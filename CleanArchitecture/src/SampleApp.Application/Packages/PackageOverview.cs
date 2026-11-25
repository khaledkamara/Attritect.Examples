using ArchitectureEngine.Abstractions;
using SampleApp.Domain.Packages;

namespace SampleApp.Application.Packages;

/// <summary>
/// Read model (CQRS): one row per package with pre-aggregated numbers, served by a database view.
/// Read models belong to Application: they describe what the app reads, not domain behavior.
/// </summary>
public class PackageOverview
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CourseCount { get; set; }
    public int TotalSeats { get; set; }
}

/// <summary>
/// A report-style page that <b>reads</b> from the PackageOverview view and would write to Packages.
/// No mapper, no joins in code: the view does the aggregation.
/// </summary>
[CrudPage("package-overview", Entity = typeof(Package), ReadEntity = typeof(PackageOverview),
    Title = "Package overview", ItemTitle = "Package", Group = "Catalog", DefaultSort = "TotalSeats desc")]
public class PackageOverviewModel
{
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains, Case = TextCase.Insensitive)]
    public string Name { get; set; } = string.Empty;

    [Grid(Title = "Courses", Sortable = true), Search(Op.Gte)]
    public int CourseCount { get; set; }

    [Grid(Title = "Seats", Sortable = true)]
    public int TotalSeats { get; set; }
}
