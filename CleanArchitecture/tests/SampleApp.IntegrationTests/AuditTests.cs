using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SampleApp.IntegrationTests;

/// <summary>The pro audit API over HTTP: history, deleted items, restore, tenant isolation, 401/403.</summary>
public class AuditTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static Uri U(string url) => new(url, UriKind.Relative);
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    private static async Task<int> CreateCity(HttpClient client, string name, int population)
    {
        using var created = await client.PostAsJsonAsync("/api/crud/cities", new { name, code = "TST", population }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Changes_are_recorded_and_an_earlier_version_can_be_restored()
    {
        var alice = factory.CreateUser("alice", tenants: "1");
        var id = await CreateCity(alice, $"Audited {Tag()}", 100);
        var city = await alice.GetFromJsonAsync<JsonElement>($"/api/crud/cities/{id}", Ct);
        using var updated = await alice.PutAsJsonAsync($"/api/crud/cities/{id}", new { name = city.GetProperty("name").GetString(), code = "TST", population = 200 }, Ct);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var history = await alice.GetFromJsonAsync<JsonElement[]>($"/api/crud/cities/{id}/history", Ct);
        Assert.Equal(["update", "create"], history!.Select(e => e.GetProperty("action").GetString()));
        var change = Assert.Single(history![0].GetProperty("changes").EnumerateArray());
        Assert.Equal(("population", 100, 200), (change.GetProperty("field").GetString(), change.GetProperty("old").GetInt32(), change.GetProperty("new").GetInt32()));
        Assert.Equal("alice", history[0].GetProperty("userName").GetString());

        var createdEntry = history[1].GetProperty("id").GetInt64();
        using var restored = await alice.PostAsync(U($"/api/crud/cities/{id}/history/{createdEntry}/restore"), null, Ct);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Equal(100, (await alice.GetFromJsonAsync<JsonElement>($"/api/crud/cities/{id}", Ct)).GetProperty("population").GetInt32());
    }

    [Fact]
    public async Task Deleted_rows_are_listed_and_can_be_brought_back()
    {
        var alice = factory.CreateUser("alice", tenants: "1");
        var name = $"Removed {Tag()}";
        var id = await CreateCity(alice, name, 300);
        using var deleted = await alice.DeleteAsync(U($"/api/crud/cities/{id}"), Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var bin = await alice.GetFromJsonAsync<JsonElement[]>("/api/crud/cities/history/recent?action=delete", Ct);
        var entry = bin!.First(e => e.GetProperty("values").GetProperty("name").GetString() == name);

        using var restored = await alice.PostAsync(U($"/api/crud/cities/{id}/history/{entry.GetProperty("id").GetInt64()}/restore"), null, Ct);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        var body = await restored.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.True(body.GetProperty("created").GetBoolean());
        Assert.True(body.GetProperty("keyReused").GetBoolean());
        Assert.Equal(id, body.GetProperty("id").GetInt32());                               // back under its old id
        var again = await alice.GetFromJsonAsync<JsonElement>($"/api/crud/cities/{id}", Ct);
        Assert.Equal(name, again.GetProperty("name").GetString());

        var stillDeleted = await alice.GetFromJsonAsync<JsonElement[]>("/api/crud/cities/history/recent?action=delete", Ct);
        Assert.DoesNotContain(stillDeleted!, e => e.GetProperty("rowId").GetString() == id.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task History_is_private_to_the_tenant_and_needs_permission()
    {
        var id = await CreateCity(factory.CreateUser("alice", tenants: "1"), $"Private {Tag()}", 1);

        var otherTenant = await factory.CreateUser("bob", tenants: "2").GetFromJsonAsync<JsonElement[]>($"/api/crud/cities/{id}/history", Ct);
        using var anonymous = await factory.CreateUser(user: null).GetAsync(U($"/api/crud/cities/{id}/history"), Ct);
        using var noPermission = await factory.CreateUser("eve", permissions: "", tenants: "1").GetAsync(U($"/api/crud/cities/{id}/history"), Ct);

        Assert.Empty(otherTenant!);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, noPermission.StatusCode);
    }
}
