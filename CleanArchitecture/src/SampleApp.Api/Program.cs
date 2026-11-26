using ArchitectureEngine.Permissions;
using ArchitectureEngine.Pro.Ui.Blazor;
using Microsoft.AspNetCore.Authentication;
using SampleApp.Api.Components;
using SampleApp.Api.Security;
using SampleApp.Application.Localization;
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
var engine = builder.Services
    .AddCrudEngine(o => o
        .AddPagesFrom(SampleApp.Application.DependencyInjection.Assembly)
        .AddPermissionPages()                 // Roles, Role permissions, User roles (Security group)
        .UseMultiTenancy<int>()
        .UseLocalization<SharedResource>())   // titles, labels and messages translated (SharedResource.ar.resx)
    .UseEntityFrameworkCore<AppDbContext>()
    .AddHttpApi(o => o.HostRole = "admin")    // the host role may do everything
    .UseDatabasePermissions<AppDbContext>()   // permissions: database roles + "permission" claims (crud:{page}:{action})
    .AddHttpAudit()                           // pro: every create/update/delete audited (who, when, what), in the same transaction
    .AddImportExport();                       // pro: Excel/CSV export of any page, import with a check-first report

// Optional tenant databases (appsettings "TenantDatabases"): e.g. tenant 42 on its own database,
// everyone else on a shared one, global data on the host database.
var tenantDatabases = builder.Configuration.GetSection("TenantDatabases");
if (tenantDatabases.Exists())
    engine.UseSampleTenantDatabases(
        tenantDatabases["Host"] ?? throw new InvalidOperationException("TenantDatabases:Host is missing."),
        tenantDatabases["Shared"] ?? throw new InvalidOperationException("TenantDatabases:Shared is missing."),
        tenantDatabases.GetSection("Dedicated").GetChildren().ToDictionary(d => d.Key, d => d.Value!));

// Authentication: the demo header sign-in exists only outside Production. Use real auth in a real app.
var auth = builder.Services.AddAuthentication(DemoAuthenticationHandler.SchemeName);
if (!builder.Environment.IsProduction())
    auth.AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(DemoAuthenticationHandler.SchemeName, null);

builder.Services.AddOpenApi();
builder.Services.AddLocalization();

// Pro: the generic admin UI at /admin, rendered from the page schemas (Interactive Server).
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCrudUi(o =>
{
    o.ShowHistory = true;        // History on rows, Deleted items on pages
    o.ShowImportExport = true;   // Export (Excel, CSV), Print, Import on pages
});
// The UI calls the API in memory, as the circuit's signed-in user (this app hosts both).
builder.Services.AddCrudUiInProcess();
builder.Services.AddScoped<DemoUserState>();                                   // demo only
builder.Services.AddScoped<ICrudUiRequestHandler, DemoUserRequestHandler>();   // demo only

var app = builder.Build();

// Demo only: create the database on startup. Real apps use migrations.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().EnsureDatabase();

app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("en")
    .AddSupportedCultures("en", "ar-SA")
    .AddSupportedUICultures("en", "ar-SA"));
app.UseAuthentication();
app.UseAntiforgery();

app.MapOpenApi();
app.MapCrudEngine();
app.MapCrudImportExport();   // GET {page}/export/{format}, GET {page}/import/template/{format}, POST {page}/import/{format}?dryRun=true
app.MapCrudAudit();   // GET {page}/{id}/history, GET {page}/history/recent?action=delete, POST {page}/{id}/history/{entryId}/restore
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/", () => Results.Redirect("/admin"));
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(CrudAdminPage).Assembly);

app.Run();

/// <summary>Exposed for integration tests (WebApplicationFactory).</summary>
public partial class Program;
