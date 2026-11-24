using System.ComponentModel.DataAnnotations;
using ArchitectureEngine.Abstractions;
using SampleApp.Domain.Nationalities;

namespace SampleApp.Application.Nationalities;

/// <summary>
/// The whole Nationality page: list, search, sort, add/edit, validation and API come from this class.
/// No controller is written; the service is customized by <see cref="NationalityService"/> (one method).
/// Tenancy: the host maintains the shared list; each tenant may add its own nationalities on top.
/// </summary>
[CrudPage("nationalities", Entity = typeof(Nationality), Title = "Nationalities", ItemTitle = "Nationality",
    Group = "Settings", DefaultSort = "Name", Tenancy = TenantScope.SharedWithTenantRows)]
public class NationalityModel
{
    [Key, Grid(Title = "Code", Sortable = true)]
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains, Case = TextCase.Insensitive), Field]
    [Required, SafeText(100), Unique]
    public string Name { get; set; } = string.Empty;

    /// <summary>Null for shared nationalities (read-only; set by the engine).</summary>
    [Grid(Title = "Tenant")]
    public int? TenantId { get; set; }
}
