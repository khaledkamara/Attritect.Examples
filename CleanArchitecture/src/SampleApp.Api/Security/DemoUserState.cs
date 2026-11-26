using ArchitectureEngine.Pro.Ui.Blazor;

namespace SampleApp.Api.Security;

/// <summary>
/// DEMO ONLY: who the admin UI acts as, per Blazor circuit. Turned into the demo sign-in headers on every
/// API call by <see cref="DemoUserRequestHandler"/>. A real app uses real authentication instead.
/// </summary>
public sealed class DemoUserState
{
    public sealed record DemoUser(string Label, string User, string Permissions, string? Tenants, string? Roles);

    public static readonly IReadOnlyDictionary<string, DemoUser> Presets = new Dictionary<string, DemoUser>
    {
        // alice may see and change city population (a [Restricted] field); bob has only crud:*, so it's hidden for him.
        ["t1"] = new("Tenant 1 user", "alice", "crud:*,crud:cities:population:view,crud:cities:population:edit", "1", null),
        ["t2"] = new("Tenant 2 user", "bob", "crud:*", "2", null),
        ["t42"] = new("Tenant 42 user", "dina", "crud:*", "42", null),
        ["viewer"] = new("Tenant 1 viewer (read-only)", "victor",
            "crud:cities:view,crud:cities:population:view,crud:nationalities:view,crud:packages:view,crud:package-overview:view", "1", null),
        ["clerk"] = new("Tenant 1 clerk (database role)", "carol", "", "1", null),
        ["admin"] = new("Admin (host)", "root", "", null, "admin"),
        ["guest"] = new("Not signed in", "", "", null, null),
    };

    public string Preset { get; private set; } = "t1";

    public string Language { get; private set; } = "en";

    public DemoUser Current => Presets[Preset];

    public void LoadFrom(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            var value = pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : "";
            if (pair[0] == "as" && Presets.ContainsKey(value)) Preset = value;
            if (pair[0] == "lang" && value is "en" or "ar-SA") Language = value;
        }
    }
}

/// <summary>DEMO ONLY: adds the demo sign-in headers and the chosen language to every admin UI API call.</summary>
public sealed class DemoUserRequestHandler(DemoUserState state) : ICrudUiRequestHandler
{
    public Task PrepareAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = state.Current;
        request.Headers.AcceptLanguage.ParseAdd(state.Language);
        if (user.User.Length == 0) return Task.CompletedTask;   // "not signed in": no headers, the API answers 401
        request.Headers.Add("X-Demo-User", user.User);
        request.Headers.Add("X-Demo-Permissions", user.Permissions);
        if (user.Tenants is not null) request.Headers.Add("X-Demo-Tenants", user.Tenants);
        if (user.Roles is not null) request.Headers.Add("X-Demo-Roles", user.Roles);
        return Task.CompletedTask;
    }
}
