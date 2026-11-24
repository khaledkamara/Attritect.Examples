using DbFirst.Api.Security;
using DbFirst.Application;
using DbFirst.Infrastructure;
using DbFirst.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing."));

// Same engine, same page models as the code-first example; only the DbContext is scaffolded.
builder.Services
    .AddCrudEngine(o => o.AddPagesFrom(ApplicationAssembly.Assembly))
    .UseEntityFrameworkCore<CatalogDbContext>()
    .AddHttpApi(o => o.HostRole = "admin");

var auth = builder.Services.AddAuthentication(DemoAuthenticationHandler.SchemeName);
if (!builder.Environment.IsProduction())
    auth.AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(DemoAuthenticationHandler.SchemeName, null);

var app = builder.Build();

// Demo only: the "existing" database is created from db/schema.sql on first run.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<CatalogDbContext>()
        .EnsureDatabaseFromScript(Path.Combine(AppContext.BaseDirectory, "schema.sql"));

app.UseAuthentication();
app.MapCrudEngine();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

/// <summary>Exposed for integration tests.</summary>
public partial class Program;
