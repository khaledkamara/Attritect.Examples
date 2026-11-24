namespace SampleApp.Domain.Cities;

/// <summary>A city, owned by one tenant.</summary>
public class City
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Short code, stored upper-case.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Capital cities can't be deleted (rule enforced in the Api's CityController).</summary>
    public bool IsCapital { get; set; }

    public int? Population { get; set; }
}
