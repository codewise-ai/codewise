using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli.SystemDesign.Wiring;

/// <summary>Registers the software design use cases: boundaries and their dependency rules.</summary>
internal static class SoftwareDesignUsecases
{
    public static IServiceCollection AddSoftwareDesign(this IServiceCollection services)
    {
        services.AddSingleton<CreateBoundary>();
        services.AddSingleton<GetBoundary>();
        services.AddSingleton<UpdateBoundary>();
        services.AddSingleton<DeleteBoundary>();
        services.AddSingleton<BindBoundary>();
        services.AddSingleton<UpdateBoundaryBinding>();
        services.AddSingleton<UnbindBoundary>();

        return services;
    }
}
