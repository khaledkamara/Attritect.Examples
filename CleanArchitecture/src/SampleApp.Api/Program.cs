using Microsoft.AspNetCore.Authentication;
using SampleApp.Api.Security;
using SampleApp.Application;
using SampleApp.Infrastructure;
using SampleApp.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing."));

// The engine: every [CrudPage] in Application becomes a full API. Overrides and handlers (NationalityService,
// CityEvents, AuditHandler) are found automatically. Pages whose entity has TenantId are tenant-owned.
builder.Services
    .AddCrudEngine(o => o.AddPagesFrom(SampleApp.Application.DependencyInjection.Assembly).UseMultiTenancy<int>())
    .UseEntityFrameworkCore<AppDbContext>()
    .AddHttpApi(o => o.HostRole = "admin");   // permissions come from "permission" claims: crud:{page}:{action}

// Authentication: the demo header sign-in exists only outside Production. Use real auth in a real app.
var auth = builder.Services.AddAuthentication(DemoAuthenticationHandler.SchemeName);
if (!builder.Environment.IsProduction())
    auth.AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(DemoAuthenticationHandler.SchemeName, null);

builder.Services.AddOpenApi();

var app = builder.Build();

// Demo only: create the database on startup. Real apps use migrations.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

app.UseAuthentication();
app.MapOpenApi();
app.MapCrudEngine();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

/// <summary>Exposed for integration tests (WebApplicationFactory).</summary>
public partial class Program;
