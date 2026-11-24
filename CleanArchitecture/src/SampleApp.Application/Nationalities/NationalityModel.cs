using System.ComponentModel.DataAnnotations;
using ArchitectureEngine.Abstractions;
using SampleApp.Domain.Nationalities;

namespace SampleApp.Application.Nationalities;

/// <summary>
/// The whole Nationality page: list, search, sort, add/edit, validation and API come from this class.
/// No controller is written; the service is customized by <see cref="NationalityService"/> (one method).
/// </summary>
[CrudPage("nationalities", Entity = typeof(Nationality), Title = "Nationalities", ItemTitle = "Nationality",
    Group = "Settings", DefaultSort = "Name")]
public class NationalityModel
{
    [Key, Grid(Title = "Code", Sortable = true)]
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains), Field]
    [Required, SafeText(100), Unique]
    public string Name { get; set; } = string.Empty;
}
