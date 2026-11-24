using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SampleApp.Application.Packages;   // CrudPages: names generated from the page models

namespace SampleApp.IntegrationTests;

/// <summary>Master-detail: Packages → Package courses, with Courses as a lookup.</summary>
public class PackageTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private readonly HttpClient _client = factory.CreateUser(); // tenant 1
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static Uri U(string url) => new(url, UriKind.Relative);
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    private static async Task<JsonElement> Created(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private async Task<int> NewId(HttpClient client, string page, object body) =>
        (await Created(await client.PostAsJsonAsync($"/api/crud/{page}", body, Ct))).GetProperty("id").GetInt32();

    [Fact]
    public async Task A_package_gets_courses_through_its_child_page()
    {
        var tag = Tag();
        var course = await NewId(_client, CrudPages.Course.Id, new { name = $"Math {tag}", durationWeeks = 6 });
        var package = await NewId(_client, "packages", new { name = $"Starter {tag}" });

        var line = await Created(await _client.PostAsJsonAsync("/api/crud/package-courses", new { packageId = package, courseId = course, seats = 20 }, Ct));
        Assert.Equal($"Math {tag}", line.GetProperty("courseName").GetString()); // flattened through the lookup

        var lines = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/package-courses?f.packageId={package}", Ct);
        Assert.Equal(1, lines.GetProperty("total").GetInt32());

        var pkg = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/packages/{package}", Ct);
        Assert.Equal(1, pkg.GetProperty("courseCount").GetInt32());   // computed in SQL
        Assert.False(pkg.GetProperty("canDelete").GetBoolean());
    }

    [Fact]
    public async Task Child_page_needs_its_package()
    {
        using var response = await _client.GetAsync(U("/api/crud/package-courses"), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Course_lookup_lists_the_tenants_courses()
    {
        var tag = Tag();
        await NewId(_client, CrudPages.Course.Id, new { name = $"Physics {tag}", durationWeeks = 8 });

        var options = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/{CrudPages.Course.Id}/lookup?q={tag}", Ct);

        Assert.Equal($"Physics {tag}", options.EnumerateArray().Single().GetProperty("text").GetString());
    }

    [Fact]
    public async Task Another_tenants_course_cannot_be_added()
    {
        var other = factory.CreateUser("other", tenants: "2");
        var foreignCourse = await NewId(other, CrudPages.Course.Id, new { name = $"Secret {Tag()}", durationWeeks = 2 });
        var package = await NewId(_client, "packages", new { name = $"Mine {Tag()}" });

        using var response = await _client.PostAsJsonAsync("/api/crud/package-courses", new { packageId = package, courseId = foreignCourse, seats = 5 }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Package_with_courses_cannot_be_deleted_and_duplicates_are_refused()
    {
        var tag = Tag();
        var course = await NewId(_client, CrudPages.Course.Id, new { name = $"Art {tag}", durationWeeks = 4 });
        var package = await NewId(_client, "packages", new { name = $"Full {tag}" });
        await NewId(_client, "package-courses", new { packageId = package, courseId = course, seats = 10 });

        using var duplicate = await _client.PostAsJsonAsync("/api/crud/package-courses", new { packageId = package, courseId = course, seats = 3 }, Ct);
        using var delete = await _client.DeleteAsync(U($"/api/crud/packages/{package}"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode); // unique index (package, course)
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);    // still has courses
    }

    [Fact]
    public async Task Courses_are_soft_deleted_restored_with_the_same_id_and_kept_while_used()
    {
        var tag = Tag();
        var course = await NewId(_client, CrudPages.Course.Id, new { name = $"Soft {tag}", durationWeeks = 3 });
        var package = await NewId(_client, "packages", new { name = $"Holder {tag}" });
        var link = await NewId(_client, "package-courses", new { packageId = package, courseId = course, seats = 1 });

        using var blocked = await _client.DeleteAsync(U($"/api/crud/courses/{course}"), Ct);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);                       // a package still uses it

        await _client.DeleteAsync(U($"/api/crud/package-courses/{link}"), Ct);
        using var deleted = await _client.DeleteAsync(U($"/api/crud/courses/{course}"), Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var schema = await _client.GetFromJsonAsync<JsonElement>("/api/crud/courses/schema", Ct);
        Assert.True(schema.GetProperty("softDelete").GetBoolean());
        var bin = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/courses/deleted?f.name={tag}", Ct);
        Assert.Equal(1, bin.GetProperty("total").GetInt32());

        var again = await NewId(_client, CrudPages.Course.Id, new { name = $"Soft {tag}", durationWeeks = 3 });   // the deleted course frees its name
        using var duplicate = await _client.PostAsync(U($"/api/crud/courses/deleted/{course}/restore"), null, Ct);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);                    // restoring would duplicate the name

        await _client.DeleteAsync(U($"/api/crud/courses/{again}"), Ct);
        using var restored = await _client.PostAsync(U($"/api/crud/courses/deleted/{course}/restore"), null, Ct);
        Assert.Equal(course, (await restored.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Package_schema_lists_its_child_page()
    {
        var schema = await _client.GetFromJsonAsync<JsonElement>("/api/crud/packages/schema", Ct);

        Assert.Equal("package-courses", schema.GetProperty("children").EnumerateArray().Single().GetProperty("page").GetString());
        Assert.Contains(schema.GetProperty("rowActions").EnumerateArray(), a => a.GetProperty("id").GetString() == "child:package-courses");
    }
}
