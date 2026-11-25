using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using ArchitectureEngine.Pro.Ui.Blazor;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace SampleApp.IntegrationTests;

/// <summary>The Blazor UI's in-process API client: the app's own pipeline, as the circuit's user, without HTTP.</summary>
public class InProcessUiTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Requests_run_through_the_pipeline_as_the_circuits_user()
    {
        factory.CreateClient().Dispose();   // starts the app (Program.cs calls AddCrudUiInProcess)

        await using var scope = factory.Services.CreateAsyncScope();
        var pipeline = scope.ServiceProvider.GetRequiredService<CrudInProcessPipeline>();
        Assert.True(pipeline.IsReady);
        using var http = new HttpClient(new CrudInProcessHandler(pipeline, scope.ServiceProvider)) { BaseAddress = new Uri("http://localhost/") };

        // Nobody signed in: the engine answers 401 as usual.
        using (var anonymous = await http.GetAsync(new Uri("api/crud/cities", UriKind.Relative), Ct))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        // The circuit's user (e.g. from cookie sign-in): no headers, no cookies needed.
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "carol"), new Claim("permission", "crud:*"), new Claim("tenant_id", "1")], "Cookies"));
        ((IHostEnvironmentAuthenticationStateProvider)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>())
            .SetAuthenticationState(Task.FromResult(new AuthenticationState(user)));

        var tag = Guid.NewGuid().ToString("N")[..8];
        using var created = await http.PostAsJsonAsync(new Uri("api/crud/cities", UriKind.Relative), new { name = $"InProc {tag}", code = "INP" }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var list = await http.GetFromJsonAsync<JsonElement>(new Uri($"api/crud/cities?f.name={tag}", UriKind.Relative), Ct);
        Assert.Equal(1, list.GetProperty("total").GetInt32());

        // Same row over real HTTP for tenant 1, invisible to tenant 2: tenant rules applied in process too.
        Assert.Equal(1, (await factory.CreateUser("alice", tenants: "1").GetFromJsonAsync<JsonElement>($"/api/crud/cities?f.name={tag}", Ct)).GetProperty("total").GetInt32());
        Assert.Equal(0, (await factory.CreateUser("bob", tenants: "2").GetFromJsonAsync<JsonElement>($"/api/crud/cities?f.name={tag}", Ct)).GetProperty("total").GetInt32());
    }
}
