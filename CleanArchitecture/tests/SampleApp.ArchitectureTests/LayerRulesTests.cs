using System.Reflection;
using SampleApp.Domain.Nationalities;

namespace SampleApp.ArchitectureTests;

/// <summary>
/// Clean Architecture dependency rules. A layer "depends on" an assembly when its compiled code
/// actually uses it (the compiler drops unused references), so these rules catch real violations.
/// </summary>
public class LayerRulesTests
{
    private const string Engine = "ArchitectureEngine";
    private const string EfCore = "Microsoft.EntityFrameworkCore";
    private const string AspNetCore = "Microsoft.AspNetCore";

    private static readonly Assembly Domain = typeof(Nationality).Assembly;
    private static readonly Assembly Application = typeof(Application.DependencyInjection).Assembly;
    private static readonly Assembly Infrastructure = typeof(Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    [Fact]
    public void Domain_depends_only_on_the_base_library_and_the_engine_contracts()
    {
        var offenders = References(Domain).Where(n => !IsBaseLibrary(n) && n != "ArchitectureEngine.Contracts").ToArray();

        Assert.True(offenders.Length == 0,
            $"Domain may reference only the .NET base library and ArchitectureEngine.Contracts, but references: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Application_does_not_depend_on_frameworks_or_outer_layers()
    {
        var refs = References(Application);

        Assert.DoesNotContain(refs, n => n.StartsWith(EfCore, StringComparison.Ordinal));
        Assert.DoesNotContain(refs, n => n.StartsWith(AspNetCore, StringComparison.Ordinal));
        Assert.DoesNotContain(Infrastructure.GetName().Name, refs);
        Assert.DoesNotContain(Api.GetName().Name, refs);
    }

    /// <summary>
    /// The extension mode this app chose (design §7.0):
    /// Strict = Application references only Abstractions (events + behaviors);
    /// Pragmatic = Application may also reference Core to override single methods by inheritance.
    /// This example is Pragmatic because NationalityService overrides one step; CityEvents and the
    /// audit handler would also work in Strict mode.
    /// </summary>
    private enum ExtensionMode { Strict, Pragmatic }

    private const ExtensionMode Mode = ExtensionMode.Pragmatic;

    [Fact]
    public void Application_uses_only_the_engine_packages_its_mode_allows()
    {
        // Both packages are framework-free (no EF Core, no ASP.NET Core); the engine's own tests guarantee that.
        string[] allowed = Mode == ExtensionMode.Strict
            ? [$"{Engine}.Abstractions"]
            : [$"{Engine}.Abstractions", $"{Engine}.Core"];

        var engineRefs = References(Application)
            .Where(n => n.StartsWith(Engine + ".", StringComparison.Ordinal))
            .ToArray();

        Assert.All(engineRefs, n => Assert.Contains(n, allowed));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_Api_or_ASP_NET_Core()
    {
        var refs = References(Infrastructure);

        Assert.DoesNotContain(Api.GetName().Name, refs);
        Assert.DoesNotContain(refs, n => n.StartsWith(AspNetCore, StringComparison.Ordinal));
    }

    private static string[] References(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

    private static bool IsBaseLibrary(string name) =>
        name is "System" or "mscorlib" or "netstandard"
        || name.StartsWith("System.", StringComparison.Ordinal);
}
