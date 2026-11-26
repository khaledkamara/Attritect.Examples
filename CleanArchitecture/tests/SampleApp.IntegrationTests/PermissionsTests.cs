using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SampleApp.IntegrationTests;

/// <summary>Database roles: carol has no permission claims, only the seeded "Clerk" role in tenant 1.</summary>
public class PermissionsTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static Uri U(string url) => new(url, UriKind.Relative);

    [Fact]
    public async Task A_database_role_grants_what_it_lists_and_nothing_else()
    {
        var carol = factory.CreateUser("carol", permissions: "", tenants: "1");
        using (var cities = await carol.GetAsync(U("/api/crud/cities"), Ct)) Assert.Equal(HttpStatusCode.OK, cities.StatusCode);
        using (var courses = await carol.PostAsJsonAsync(U("/api/crud/courses"), new { name = $"Role {Guid.NewGuid():N}"[..20], durationWeeks = 2, level = 1 }, Ct))
            Assert.Equal(HttpStatusCode.Created, courses.StatusCode);
        using (var city = await carol.PostAsJsonAsync(U("/api/crud/cities"), new { name = "Nope", code = "NOP" }, Ct))
            Assert.Equal(HttpStatusCode.Forbidden, city.StatusCode);
        using (var packages = await carol.GetAsync(U("/api/crud/packages"), Ct)) Assert.Equal(HttpStatusCode.Forbidden, packages.StatusCode);

        // The role is for tenant 1 only.
        var elsewhere = factory.CreateUser("carol", permissions: "", tenants: "2");
        using var other = await elsewhere.GetAsync(U("/api/crud/cities"), Ct);
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);
    }

    [Fact]
    public async Task Only_the_host_changes_roles_and_changes_apply_on_the_next_request()
    {
        // A tenant user with crud:* may read the roles but not change them (they apply across tenants).
        var alice = factory.CreateUser("alice", tenants: "1");
        var roles = await alice.GetFromJsonAsync<JsonElement>("/api/crud/crud-roles", Ct);
        Assert.Contains(roles.GetProperty("items").EnumerateArray(), r => r.GetProperty("name").GetString() == "Clerk");
        using (var sneaky = await alice.PostAsJsonAsync(U("/api/crud/crud-roles"), new { name = "Sneaky" }, Ct))
            Assert.Equal(HttpStatusCode.Forbidden, sneaky.StatusCode);

        // The host creates a role and gives it to dave: dave sees packages from the next request on.
        var admin = factory.CreateUser("root", permissions: "", tenants: null, roles: "admin");
        var dave = factory.CreateUser("dave", permissions: "", tenants: "1");
        using (var before = await dave.GetAsync(U("/api/crud/packages"), Ct)) Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);

        using var role = await admin.PostAsJsonAsync(U("/api/crud/crud-roles"), new { name = $"Planner {Guid.NewGuid():N}"[..20] }, Ct);
        Assert.Equal(HttpStatusCode.Created, role.StatusCode);
        var roleId = (await role.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();
        using (var granted = await admin.PostAsJsonAsync(U("/api/crud/crud-role-permissions"), new { roleId, permission = "crud:packages:view" }, Ct))
            Assert.Equal(HttpStatusCode.Created, granted.StatusCode);
        using (var assigned = await admin.PostAsJsonAsync(U("/api/crud/crud-user-roles"), new { userId = "dave", roleId }, Ct))
            Assert.Equal(HttpStatusCode.Created, assigned.StatusCode);
        using (var after = await dave.GetAsync(U("/api/crud/packages"), Ct)) Assert.Equal(HttpStatusCode.OK, after.StatusCode);

        // The permission catalog (for the role editor) is there for the host.
        var catalog = await admin.GetFromJsonAsync<JsonElement>("/api/crud/pages/permissions", Ct);
        Assert.Contains(catalog.EnumerateArray(), e => e.GetProperty("permission").GetString() == "cities");
    }
}
