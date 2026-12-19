using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli.Development.Wiring;

/// <summary>Registers the development use cases: components, placeholder values and capabilities.</summary>
internal static class DevelopmentUsecases
{
    public static IServiceCollection AddDevelopment(this IServiceCollection services)
    {
        services.AddSingleton<GetComponent>();
        services.AddSingleton<UpdateComponent>();
        services.AddSingleton<SetComponent>();
        services.AddSingleton<RegisterComponent>();
        services.AddSingleton<GetPlaceholderValue>();
        services.AddSingleton<SetPlaceholderValue>();
        services.AddSingleton<GetComponentPlaceholderValues>();
        services.AddSingleton<CheckComponentSourceSync>();
        services.AddSingleton<SetCapability>();

        return services;
    }
}
