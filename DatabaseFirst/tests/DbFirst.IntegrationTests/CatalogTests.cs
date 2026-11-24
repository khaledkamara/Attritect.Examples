using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DbFirst.IntegrationTests;

/// <summary>Runs the real Api on a fresh database created from db/schema.sql.</summary>
public sealed class DbFirstFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"dbfirst-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath};Pooling=False");
        builder.UseEnvironment("Testing");
    }

    public HttpClient CreateUser()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-User", "tester");
        client.DefaultRequestHeaders.Add("X-Demo-Permissions", "crud:*");
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try { File.Delete(_dbPath); }
        catch (IOException) { /* best effort */ }
    }
}

/// <summary>The same Packages → Courses pages as the code-first example, over a scaffolded model.</summary>
public class CatalogTests(DbFirstFactory factory) : IClassFixture<DbFirstFactory>
{
    private readonly HttpClient _client = factory.CreateUser();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    private async Task<JsonElement> Post(string page, object body)
    {
        using var response = await _client.PostAsJsonAsync($"/api/crud/{page}", body, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    [Fact]
    public async Task Master_detail_works_on_the_scaffolded_model()
    {
        var tag = Tag();
        var course = (await Post("courses", new { name = $"Chemistry {tag}", durationWeeks = 10 })).GetProperty("id").GetInt32();
        var package = (await Post("packages", new { name = $"Science {tag}" })).GetProperty("id").GetInt32();
        var line = await Post("package-courses", new { packageId = package, courseId = course, seats = 15 });

        Assert.Equal($"Chemistry {tag}", line.GetProperty("courseName").GetString());

        var pkg = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/packages/{package}", Ct);
        Assert.Equal(1, pkg.GetProperty("courseCount").GetInt32());

        using var delete = await _client.DeleteAsync(new Uri($"/api/crud/packages/{package}", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode); // FK from the existing schema
    }

    [Fact]
    public async Task Unknown_course_is_a_validation_error()
    {
        var package = (await Post("packages", new { name = $"Empty {Tag()}" })).GetProperty("id").GetInt32();

        using var response = await _client.PostAsJsonAsync("/api/crud/package-courses", new { packageId = package, courseId = 999_999, seats = 1 }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public void Scaffolded_Domain_references_nothing()
    {
        var refs = typeof(DbFirst.Domain.Entities.Course).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        Assert.All(refs, name => Assert.True(name is "System" or "netstandard" || name.StartsWith("System.", StringComparison.Ordinal), name));
    }
}
