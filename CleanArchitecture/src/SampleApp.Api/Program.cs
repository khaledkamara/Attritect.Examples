using SampleApp.Application;
using SampleApp.Infrastructure;
using SampleApp.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing."));

// The engine: every [CrudPage] in Application becomes a full API. Overrides (NationalityService,
// CityController) are found automatically.
builder.Services
    .AddCrudEngine(o => o.AddPagesFrom(SampleApp.Application.DependencyInjection.Assembly))
    .UseEntityFrameworkCore<AppDbContext>()
    .AddHttpApi();

builder.Services.AddOpenApi();

var app = builder.Build();

// Demo only: create the database on startup. Real apps use migrations.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

app.MapOpenApi();
app.MapCrudEngine();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

/// <summary>Exposed for integration tests (WebApplicationFactory).</summary>
public partial class Program;
