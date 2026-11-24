using ArchitectureEngine.Abstractions;

namespace SampleApp.Application.Cities;

/// <summary>
/// The City page's business rules, as events: override only what's needed. Found automatically,
/// needs only ArchitectureEngine.Abstractions (works in Strict mode). Replaces the earlier
/// CityController override.
/// </summary>
public class CityEvents : CrudPageEvents<CityModel>
{
    protected override Task OnCreatingAsync(Creating<CityModel> e, CancellationToken cancellationToken)
    {
        e.Model.Code = e.Model.Code.ToUpperInvariant();
        return Task.CompletedTask;
    }

    protected override Task OnUpdatingAsync(Updating<CityModel> e, CancellationToken cancellationToken)
    {
        e.Model.Code = e.Model.Code.ToUpperInvariant();
        if (e.Original.IsCapital && !e.Model.IsCapital)
            e.AddError("isCapital", "A capital city can't be downgraded here.");
        return Task.CompletedTask;
    }

    protected override Task OnDeletingAsync(Deleting<CityModel> e, CancellationToken cancellationToken)
    {
        if (e.Model.IsCapital)
            e.Cancel($"'{e.Model.Name}' is a capital city and can't be deleted.");
        return Task.CompletedTask;
    }
}
