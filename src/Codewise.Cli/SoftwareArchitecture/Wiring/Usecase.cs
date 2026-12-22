using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli.SoftwareArchitecture.Wiring;

/// <summary>
/// Registers the architecture design use cases: layers, component types, capability types
/// and their assets.
/// </summary>
internal static class ArchitectureDesignUsecases
{
    public static IServiceCollection AddArchitectureDesign(this IServiceCollection services)
    {
        services.AddSingleton<CreateCapabilityType>();
        services.AddSingleton<UpdateCapabilityType>();
        services.AddSingleton<CreateCapabilitySlot>();
        services.AddSingleton<UpdateCapabilitySlot>();
        services.AddSingleton<DeleteCapabilitySlot>();

        services.AddSingleton<CreateModule>();
        services.AddSingleton<UpdateModuleRoot>();
        services.AddSingleton<CreateArchitecture>();
        services.AddSingleton<UpdateArchitecture>();
        services.AddSingleton<DeleteLayer>();
        services.AddSingleton<DeleteComponentType>();
        services.AddSingleton<DeleteModule>();
        services.AddSingleton<CreateLayer>();
        services.AddSingleton<GetLayer>();
        services.AddSingleton<UpdateLayer>();

        services.AddSingleton<CreateComponentType>();
        services.AddSingleton<GetComponentType>();
        services.AddSingleton<UpdateComponentType>();
        services.AddSingleton<GetComponentTypeContext>();
        services.AddSingleton<GetComponentTypeContentTemplate>();
        services.AddSingleton<SetComponentTypeContentTemplate>();
        services.AddSingleton<GetComponentTypePathTemplate>();
        services.AddSingleton<SetComponentTypePathTemplate>();
        services.AddSingleton<GetComponentTypeSample>();
        services.AddSingleton<SetComponentTypeSample>();
        services.AddSingleton<PreviewComponent>();
        services.AddSingleton<PreviewSlotComponent>();

        return services;
    }
}
