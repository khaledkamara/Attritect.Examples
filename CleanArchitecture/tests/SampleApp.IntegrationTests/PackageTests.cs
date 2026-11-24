using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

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
        var course = await NewId(_client, "courses", new { name = $"Math {tag}", durationWeeks = 6 });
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
        await NewId(_client, "courses", new { name = $"Physics {tag}", durationWeeks = 8 });

        var options = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/courses/lookup?q={tag}", Ct);

        Assert.Equal($"Physics {tag}", options.EnumerateArray().Single().GetProperty("text").GetString());
    }

    [Fact]
    public async Task Another_tenants_course_cannot_be_added()
    {
        var other = factory.CreateUser("other", tenants: "2");
        var foreignCourse = await NewId(other, "courses", new { name = $"Secret {Tag()}", durationWeeks = 2 });
        var package = await NewId(_client, "packages", new { name = $"Mine {Tag()}" });

        using var response = await _client.PostAsJsonAsync("/api/crud/package-courses", new { packageId = package, courseId = foreignCourse, seats = 5 }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Package_with_courses_cannot_be_deleted_and_duplicates_are_refused()
    {
        var tag = Tag();
        var course = await NewId(_client, "courses", new { name = $"Art {tag}", durationWeeks = 4 });
        var package = await NewId(_client, "packages", new { name = $"Full {tag}" });
        await NewId(_client, "package-courses", new { packageId = package, courseId = course, seats = 10 });

        using var duplicate = await _client.PostAsJsonAsync("/api/crud/package-courses", new { packageId = package, courseId = course, seats = 3 }, Ct);
        using var delete = await _client.DeleteAsync(U($"/api/crud/packages/{package}"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode); // unique index (package, course)
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);    // still has courses
    }

    [Fact]
    public async Task Package_schema_lists_its_child_page()
    {
        var schema = await _client.GetFromJsonAsync<JsonElement>("/api/crud/packages/schema", Ct);

        Assert.Equal("package-courses", schema.GetProperty("children").EnumerateArray().Single().GetProperty("page").GetString());
        Assert.Contains(schema.GetProperty("rowActions").EnumerateArray(), a => a.GetProperty("id").GetString() == "child:package-courses");
    }
}
