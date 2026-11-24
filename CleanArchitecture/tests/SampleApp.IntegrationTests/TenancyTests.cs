using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SampleApp.IntegrationTests;

/// <summary>The example's tenancy and permission rules, end to end.</summary>
public class TenancyTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static Uri U(string url) => new(url, UriKind.Relative);

    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    [Fact]
    public async Task Cities_belong_to_one_tenant()
    {
        var tenant1 = factory.CreateUser("u1", tenants: "1");
        var tenant2 = factory.CreateUser("u2", tenants: "2");
        var tag = Tag();

        using var created = await tenant1.PostAsJsonAsync("/api/crud/cities", new { name = $"Private {tag}", code = "PRV" }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();

        var seenBy2 = await tenant2.GetFromJsonAsync<JsonElement>($"/api/crud/cities?f.name={tag}", Ct);
        using var get2 = await tenant2.GetAsync(U($"/api/crud/cities/{id}"), Ct);

        Assert.Equal(0, seenBy2.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, get2.StatusCode);
    }

    [Fact]
    public async Task Admin_maintains_shared_nationalities_and_tenants_add_their_own()
    {
        var admin = factory.CreateUser("admin", permissions: "", tenants: null, roles: "admin");
        var tenant1 = factory.CreateUser("u1", tenants: "1");
        var tenant2 = factory.CreateUser("u2", tenants: "2");
        var tag = Tag();

        using var shared = await admin.PostAsJsonAsync("/api/crud/nationalities", new { name = $"Shared {tag}" }, Ct);
        using var own = await tenant1.PostAsJsonAsync("/api/crud/nationalities", new { name = $"Own {tag}" }, Ct);
        Assert.Equal(HttpStatusCode.Created, shared.StatusCode);
        Assert.Equal(HttpStatusCode.Created, own.StatusCode);

        var list1 = await tenant1.GetFromJsonAsync<JsonElement>($"/api/crud/nationalities?f.name={tag}", Ct);
        var list2 = await tenant2.GetFromJsonAsync<JsonElement>($"/api/crud/nationalities?f.name={tag}", Ct);
        Assert.Equal(2, list1.GetProperty("total").GetInt32()); // shared + own
        Assert.Equal(1, list2.GetProperty("total").GetInt32()); // shared only

        var sharedId = (await shared.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();
        using var tenantDelete = await tenant1.DeleteAsync(U($"/api/crud/nationalities/{sharedId}"), Ct);
        Assert.Equal(HttpStatusCode.NotFound, tenantDelete.StatusCode); // tenants can't touch shared rows
    }

    [Fact]
    public async Task Anonymous_and_unpermitted_callers_are_refused()
    {
        using var anonymous = await factory.CreateUser(user: null).GetAsync(U("/api/crud/cities"), Ct);
        using var viewer = await factory.CreateUser("viewer", permissions: "crud:cities:view")
            .PostAsJsonAsync("/api/crud/cities", new { name = "Nope", code = "N" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, viewer.StatusCode);
    }
}
