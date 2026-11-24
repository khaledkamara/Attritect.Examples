using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SampleApp.Infrastructure.Persistence;

namespace SampleApp.IntegrationTests;

/// <summary>Read model page: lists come from a database view (CQRS).</summary>
public class PackageOverviewTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private readonly HttpClient _client = factory.CreateUser();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<int> NewId(string page, object body)
    {
        using var response = await _client.PostAsJsonAsync($"/api/crud/{page}", body, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Overview_aggregates_in_the_view()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var a = await NewId("courses", new { name = $"A {tag}", durationWeeks = 1 });
        var b = await NewId("courses", new { name = $"B {tag}", durationWeeks = 1 });
        var package = await NewId("packages", new { name = $"Overview {tag}" });
        await NewId("package-courses", new { packageId = package, courseId = a, seats = 10 });
        await NewId("package-courses", new { packageId = package, courseId = b, seats = 5 });

        var page = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/package-overview?f.name={tag}", Ct);
        var row = page.GetProperty("items").EnumerateArray().Single();

        Assert.Equal(2, row.GetProperty("courseCount").GetInt32());
        Assert.Equal(15, row.GetProperty("totalSeats").GetInt32());
    }
}

/// <summary>Runs the Api with tenant databases: tenant 42 dedicated, tenants 1 and 2 shared, global data on the host.</summary>
public sealed class TenantDatabasesFactory : WebApplicationFactory<Program>
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"sample-tenants-{Guid.NewGuid():N}");

    public string Connection(string name) => $"Data Source={Path.Combine(_dir, name + ".db")};Pooling=False";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(_dir);
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", Connection("host"));
        builder.UseSetting("TenantDatabases:Host", Connection("host"));
        builder.UseSetting("TenantDatabases:Shared", Connection("shared"));
        builder.UseSetting("TenantDatabases:Dedicated:42", Connection("tenant42"));
    }

    public HttpClient CreateUser(string tenant)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-User", $"user-{tenant}");
        client.DefaultRequestHeaders.Add("X-Demo-Permissions", "crud:*");
        client.DefaultRequestHeaders.Add("X-Demo-Tenants", tenant);
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, recursive: true); }
        catch (IOException) { /* best effort */ }
    }
}

public class TenantDatabaseExampleTests(TenantDatabasesFactory factory) : IClassFixture<TenantDatabasesFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<int> Cities(string database)
    {
        await using var db = DatabaseSetup.Open(factory.Connection(database));
        return await db.Cities.CountAsync(Ct);
    }

    [Fact]
    public async Task Tenant_42_has_its_own_database_while_1_and_2_share_one()
    {
        foreach (var tenant in new[] { "1", "2", "42" })
        {
            using var response = await factory.CreateUser(tenant).PostAsJsonAsync("/api/crud/cities",
                new { name = $"City of {tenant}", code = $"C{tenant}" }, Ct);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        Assert.Equal(2, await Cities("shared"));
        Assert.Equal(1, await Cities("tenant42"));

        var seenBy42 = await factory.CreateUser("42").GetFromJsonAsync<JsonElement>("/api/crud/cities", Ct);
        Assert.Equal("City of 42", seenBy42.GetProperty("items").EnumerateArray().Single().GetProperty("name").GetString());
    }
}
