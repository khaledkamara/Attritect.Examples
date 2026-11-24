using Microsoft.Extensions.DependencyInjection;

namespace SampleApp.Application;

/// <summary>Registers the Application layer.</summary>
public static class DependencyInjection
{
    /// <summary>The assembly holding the page models and their overrides (scanned by the engine).</summary>
    public static System.Reflection.Assembly Assembly => typeof(DependencyInjection).Assembly;

    /// <summary>Application services that aren't engine pages (hooks, validators, hand-written use cases).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<Auditing.AuditTrail>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
