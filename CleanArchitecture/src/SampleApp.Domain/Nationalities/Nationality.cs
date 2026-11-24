namespace SampleApp.Domain.Nationalities;

/// <summary>A nationality: shared by everyone (TenantId null) or added by one tenant.</summary>
/// <remarks>
/// <see cref="TenantId"/> is detected by the engine by convention, so the entity needs no
/// engine interface and Domain stays free of any framework reference.
/// </remarks>
public class Nationality
{
    public int Id { get; set; }

    public int? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
}
