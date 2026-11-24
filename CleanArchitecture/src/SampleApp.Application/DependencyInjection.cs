using Microsoft.Extensions.DependencyInjection;

namespace SampleApp.Application;

/// <summary>Registers the Application layer.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Application services. From engine phase 1 on, this is also where the app's page models,
    /// hooks and validators are handed to the engine.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services;
    }
}
