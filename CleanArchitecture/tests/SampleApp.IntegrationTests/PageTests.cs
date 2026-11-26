using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace SampleApp.IntegrationTests;

/// <summary>The two example pages, end to end over HTTP, including the one-method overrides.</summary>
public class PageTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private readonly HttpClient _client = factory.CreateUser(); // tenant 1, all permissions
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<JsonElement> Post(string page, object body)
    {
        using var response = await _client.PostAsJsonAsync($"/api/crud/{page}", body, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private static string Unique(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..20];

    // ------------------------------------------------------------ nationalities (default controller)

    [Fact]
    public async Task Nationality_page_works_end_to_end()
    {
        var name = Unique("Nation");
        var created = await Post("nationalities", new { name });
        var id = created.GetProperty("id").GetInt32();

        var found = await _client.GetFromJsonAsync<JsonElement>($"/api/crud/nationalities?f.name={Uri.EscapeDataString(name[7..])}", Ct);
        Assert.Equal(1, found.GetProperty("total").GetInt32());

        using var put = await _client.PutAsJsonAsync($"/api/crud/nationalities/{id}", new { name = name + "x" }, Ct);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        using var delete = await _client.DeleteAsync(new Uri($"/api/crud/nationalities/{id}", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    [Fact]
    public async Task NationalityService_override_normalizes_names()
    {
        var created = await Post("nationalities", new { name = "  Saudi    Arabia " });

        Assert.Equal("Saudi Arabia", created.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Nationality_validation_and_uniqueness()
    {
        using var empty = await _client.PostAsJsonAsync("/api/crud/nationalities", new { name = "" }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var name = Unique("Dup");
        await Post("nationalities", new { name });
        using var duplicate = await _client.PostAsJsonAsync("/api/crud/nationalities", new { name }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.False(await _client.GetFromJsonAsync<bool>($"/api/crud/nationalities/unique/name?value={Uri.EscapeDataString(name)}", Ct));
    }

    // ------------------------------------------------------------ cities (rules in CityEvents)

    [Fact]
    public async Task CityEvents_block_deleting_a_capital()
    {
        var capital = await Post("cities", new { name = Unique("Capital"), code = "cap", isCapital = true });

        using var response = await _client.DeleteAsync(new Uri($"/api/crud/cities/{capital.GetProperty("id").GetInt32()}", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CityEvents_upper_case_codes_and_guard_capital_downgrades()
    {
        var capital = await Post("cities", new { name = Unique("Cap2"), code = "abc", isCapital = true });
        Assert.Equal("ABC", capital.GetProperty("code").GetString());

        using var downgrade = await _client.PutAsJsonAsync($"/api/crud/cities/{capital.GetProperty("id").GetInt32()}",
            new { name = capital.GetProperty("name").GetString(), code = "abc", isCapital = false }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, downgrade.StatusCode);
    }

    [Fact]
    public async Task Audit_handler_records_writes_on_every_page()
    {
        var trail = factory.Services.GetRequiredService<SampleApp.Application.Auditing.AuditTrail>();
        var city = await Post("cities", new { name = Unique("Audit"), code = "AUD" });
        var nationality = await Post("nationalities", new { name = Unique("Audit") });

        Assert.Contains(trail.Entries, e => e.Page == "cities" && e.Action == "created" && Equals(e.Id, city.GetProperty("id").GetInt32()));
        Assert.Contains(trail.Entries, e => e.Page == "nationalities" && e.Action == "created" && Equals(e.Id, nationality.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task Cities_keep_default_behavior_for_everything_else()
    {
        var city = await Post("cities", new { name = Unique("Town"), code = "TWN", population = 1200 });
        var id = city.GetProperty("id").GetInt32();

        using var put = await _client.PutAsJsonAsync($"/api/crud/cities/{id}", new { name = city.GetProperty("name").GetString(), code = "TWN", population = 1500 }, Ct);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(1500, (await put.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("population").GetInt32());

        using var delete = await _client.DeleteAsync(new Uri($"/api/crud/cities/{id}", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode); // base.Delete for non-capitals
    }

    [Fact]
    public async Task City_search_with_between()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        await Post("cities", new { name = $"Small {tag}", code = "S", population = 1_000 });
        await Post("cities", new { name = $"Mid {tag}", code = "M", population = 50_000 });
        await Post("cities", new { name = $"Big {tag}", code = "B", population = 2_000_000 });

        var page = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/crud/cities?f.name={tag}&f.population.from=10000&f.population.to=100000", Ct);

        Assert.Equal(1, page.GetProperty("total").GetInt32());
        Assert.StartsWith("Mid", page.GetProperty("items")[0].GetProperty("name").GetString(), StringComparison.Ordinal);
    }

    // ------------------------------------------------------------ discovery & contract

    [Fact]
    public async Task Pages_and_schema_are_served()
    {
        var pages = await _client.GetFromJsonAsync<JsonElement>("/api/crud/pages", Ct);
        Assert.Equal(["cities", "courses", "crud-role-permissions", "crud-roles", "crud-user-roles", "nationalities", "package-courses", "package-overview", "packages"],
            pages.EnumerateArray().Select(p => p.GetProperty("id").GetString()).Order());

        var schema = await _client.GetFromJsonAsync<JsonElement>("/api/crud/cities/schema", Ct);
        Assert.Equal("City", schema.GetProperty("itemTitle").GetString());
        Assert.Contains(schema.GetProperty("search").EnumerateArray(), s => s.GetProperty("op").GetString() == "between");
    }

    [Fact]
    public async Task OpenApi_document_lists_the_pages()
    {
        var doc = await _client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Ct);

        Assert.Contains("/api/crud/nationalities", doc, StringComparison.Ordinal);
        Assert.Contains("/api/crud/cities/{id}", doc, StringComparison.Ordinal);
    }
}
