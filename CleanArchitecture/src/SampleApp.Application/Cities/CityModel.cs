using System.ComponentModel.DataAnnotations;
using ArchitectureEngine.Abstractions;
using SampleApp.Domain.Cities;

namespace SampleApp.Application.Cities;

/// <summary>
/// The whole City page. Service and controller are the engine defaults; nothing is customized in the Api
/// layer. Its rules live in CityEvents (page events).
/// </summary>
[CrudPage("cities", Entity = typeof(City), Title = "Cities", ItemTitle = "City", Group = "Settings", DefaultSort = "Name")]
public class CityModel
{
    [Key, Grid(Title = "Id", Sortable = true)]
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains), Field]
    [Required, SafeText(100), Unique]
    public string Name { get; set; } = string.Empty;

    [Grid, Search(Op.Eq), Field]
    [Required, SafeText(10)]
    public string Code { get; set; } = string.Empty;

    [Grid, Search(Op.Eq), Field(Label = "Capital")]
    public bool IsCapital { get; set; }

    // Restricted: needs crud:cities:population:view to see, :edit to change (wildcards like crud:* don't grant it).
    [Grid(Sortable = true, Format = "N0"), Search(Op.Between), Field, Restricted("population")]
    [Range(0, 100_000_000)]
    public int? Population { get; set; }
}
