using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SampleApp.IntegrationTests;

/// <summary>The pro import/export API over HTTP.</summary>
public class ImportExportTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static Uri U(string url) => new(url, UriKind.Relative);
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    private static ByteArrayContent Csv(string text)
    {
        var content = new ByteArrayContent(Encoding.UTF8.GetBytes(text));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return content;
    }

    [Fact]
    public async Task Export_downloads_the_filtered_grid_as_excel_and_csv()
    {
        var alice = factory.CreateUser("alice", tenants: "1");
        var tag = Tag();
        using var created = await alice.PostAsJsonAsync("/api/crud/cities", new { name = $"Export {tag}", code = "EXP", population = 42 }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var xlsx = await alice.GetAsync(U($"/api/crud/cities/export/xlsx?f.name={tag}"), Ct);
        Assert.Equal(HttpStatusCode.OK, xlsx.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsx.Content.Headers.ContentType?.MediaType);
        var bytes = await xlsx.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal((byte)'P', bytes[0]);   // a zip package

        var csv = await alice.GetStringAsync(U($"/api/crud/cities/export/csv?f.name={tag}"), Ct);
        var lines = csv.TrimStart('﻿').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.Contains($"Export {tag}", lines[1], StringComparison.Ordinal);
        Assert.Contains("42", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Import_checks_first_then_creates_rows_for_the_callers_tenant()
    {
        var alice = factory.CreateUser("alice", tenants: "1");
        var tag = Tag();
        var file = $"Name,Code,Population\r\nImported A {tag},AAA,100\r\nImported B {tag},BBB,200\r\n";

        using var check = await alice.PostAsync(U("/api/crud/cities/import/csv?dryRun=true"), Csv(file), Ct);
        var report = await check.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        Assert.Equal((true, 0, 0), (report.GetProperty("dryRun").GetBoolean(), report.GetProperty("failed").GetInt32(), report.GetProperty("created").GetInt32()));
        Assert.Equal(0, (await alice.GetFromJsonAsync<JsonElement>($"/api/crud/cities?f.name={tag}", Ct)).GetProperty("total").GetInt32());

        using var import = await alice.PostAsync(U("/api/crud/cities/import/csv"), Csv(file), Ct);
        report = await import.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.True(report.GetProperty("imported").GetBoolean());
        Assert.Equal(2, report.GetProperty("created").GetInt32());
        Assert.Equal(2, (await alice.GetFromJsonAsync<JsonElement>($"/api/crud/cities?f.name={tag}", Ct)).GetProperty("total").GetInt32());
        Assert.Equal(0, (await factory.CreateUser("bob", tenants: "2").GetFromJsonAsync<JsonElement>($"/api/crud/cities?f.name={tag}", Ct)).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Import_reports_row_errors_and_needs_permission()
    {
        var alice = factory.CreateUser("alice", tenants: "1");
        using var bad = await alice.PostAsync(U("/api/crud/cities/import/csv"), Csv($"Name,Population\r\n,abc\r\n"), Ct);
        var report = await bad.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.False(report.GetProperty("imported").GetBoolean());
        var fields = report.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("field").GetString()).ToList();
        Assert.Contains("name", fields);
        Assert.Contains("population", fields);

        using var anonymous = await factory.CreateUser(user: null).PostAsync(U("/api/crud/cities/import/csv"), Csv("Name\r\nX\r\n"), Ct);
        using var viewer = await factory.CreateUser("viewer", permissions: "crud:cities:view").PostAsync(U("/api/crud/cities/import/csv"), Csv("Name\r\nX\r\n"), Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, viewer.StatusCode);
    }
}
