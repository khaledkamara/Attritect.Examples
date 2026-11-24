using System.Text.RegularExpressions;
using ArchitectureEngine.Core.Services;
using SampleApp.Domain.Nationalities;

namespace SampleApp.Application.Nationalities;

/// <summary>
/// Overrides exactly ONE step of the default pipeline: names are normalized before they're written
/// ("  Saudi   Arabia " → "Saudi Arabia"). Every other behavior (list, search, validation, delete, ...)
/// is the engine default. Picked up automatically; no registration.
/// </summary>
public partial class NationalityService(CrudServiceContext<NationalityModel, Nationality> context)
    : CrudService<NationalityModel, Nationality>(context)
{
    protected override async Task MapToEntityAsync(NationalityModel model, Nationality entity, bool isNew, CancellationToken cancellationToken)
    {
        await base.MapToEntityAsync(model, entity, isNew, cancellationToken);
        entity.Name = Whitespace().Replace(entity.Name.Trim(), " ");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
