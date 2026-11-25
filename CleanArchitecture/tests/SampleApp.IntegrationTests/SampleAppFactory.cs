using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SampleApp.IntegrationTests;

/// <summary>Runs the real Api against its own temporary SQLite database file.</summary>
public sealed class SampleAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"sampleapp-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath};Pooling=False");
        builder.UseEnvironment("Testing");
    }

    /// <summary>A client signed in through the demo headers. <paramref name="user"/> null = anonymous.</summary>
    public const string AllPermissions = "crud:*,crud:cities:population:view,crud:cities:population:edit";

    public HttpClient CreateUser(string? user = "user", string permissions = AllPermissions, string? tenants = "1", string? roles = null, string? activeTenant = null)
    {
        var client = CreateClient();
        if (user is not null)
        {
            client.DefaultRequestHeaders.Add("X-Demo-User", user);
            client.DefaultRequestHeaders.Add("X-Demo-Permissions", permissions);
            if (tenants is not null) client.DefaultRequestHeaders.Add("X-Demo-Tenants", tenants);
            if (roles is not null) client.DefaultRequestHeaders.Add("X-Demo-Roles", roles);
        }

        if (activeTenant is not null) client.DefaultRequestHeaders.Add("X-Tenant", activeTenant);
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try { File.Delete(_dbPath); }
        catch (IOException) { /* best effort */ }
    }
}
