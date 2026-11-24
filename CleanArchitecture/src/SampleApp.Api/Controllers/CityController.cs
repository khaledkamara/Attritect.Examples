using ArchitectureEngine.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using SampleApp.Application.Cities;

namespace SampleApp.Api.Controllers;

/// <summary>
/// Overrides exactly ONE action of the generated controller: capital cities can't be deleted.
/// List, get, create, update, schema and the unique check are the engine defaults. The engine finds
/// this class automatically and uses it instead of the generated controller for the "cities" page.
/// </summary>
public class CityController(CrudControllerContext<CityModel> context) : CrudController<CityModel>(context)
{
    public override async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var city = await Context.Service.GetAsync(id, cancellationToken);
        if (city.IsCapital)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: $"'{city.Name}' is a capital city and can't be deleted.");

        return await base.Delete(id, cancellationToken);
    }
}
