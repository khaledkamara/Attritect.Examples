using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Minimal.Tests;

/// <summary>Runs the quickstart on a fresh SQLite file.</summary>
public sealed class MinimalFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"minimal-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath};Pooling=False");
        builder.UseEnvironment("Testing");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try { File.Delete(_dbPath); }
        catch (IOException) { /* best effort */ }
    }
}

/// <summary>What the README promises: a working CRUD API from one class.</summary>
public class TodoTests(MinimalFactory factory) : IClassFixture<MinimalFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_search_update_and_delete()
    {
        using var created = await _client.PostAsJsonAsync("/api/crud/todos", new { title = "Write docs", priority = 3, due = "2026-12-01" }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var todo = await created.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var id = todo.GetProperty("id").GetInt32();

        using var duplicate = await _client.PostAsJsonAsync("/api/crud/todos", new { title = "Write docs" }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);                  // [Unique]

        var found = await _client.GetFromJsonAsync<JsonElement>("/api/crud/todos?f.priority=3&f.title=docs", Ct);
        Assert.Equal(1, found.GetProperty("total").GetInt32());

        using var updated = await _client.PutAsJsonAsync($"/api/crud/todos/{id}", new { id, title = "Write docs", priority = 3, done = true }, Ct);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        using var deleted = await _client.DeleteAsync($"/api/crud/todos/{id}", Ct);
        Assert.True(deleted.IsSuccessStatusCode);
        using var gone = await _client.GetAsync($"/api/crud/todos/{id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task The_schema_lists_the_enum_choices()
    {
        var schema = await _client.GetFromJsonAsync<JsonElement>("/api/crud/todos/schema", Ct);
        var priority = schema.GetProperty("fields").EnumerateArray().Single(f => f.GetProperty("name").GetString() == "priority");
        Assert.Equal(["Low", "Normal", "Very high"], priority.GetProperty("choices").EnumerateArray().Select(c => c.GetProperty("text").GetString()));
    }
}
