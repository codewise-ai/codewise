using Codewise.Cli.SoftwareArchitecture.Wiring;
using Codewise.Cli.ReadModel.Wiring;
using Codewise.Cli.Development.Wiring;
using Codewise.Cli.Recipes.Wiring;
using Codewise.Cli.Shared.Wiring;
using Codewise.Cli.SystemDesign.Wiring;
using Codewise.Cli.Workspace.Wiring;

using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Cli;

/// <summary>
/// Shared composition root for the web host and the MCP host. Both hosts differ only in
/// transport and in which process directories they use, never in which adapters are bound.
/// The registrations themselves live per application boundary under Wiring/.
/// </summary>
public sealed record CodewiseServiceOptions(
    string ProjectDirectory,
    string SpecificationsDirectory,
    string DataDirectory,
    IModuleRepository ModuleRepository,
    IBoundaryCatalogRepository BoundaryCatalogRepository);

public static class CodewiseServices
{
    public static IServiceCollection AddCodewise(this IServiceCollection services, CodewiseServiceOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        services.AddShared(options);
        services.AddArchitectureQuery();
        services.AddArchitectureDesign();
        services.AddSoftwareDesign();
        services.AddDevelopment();
        services.AddRecipes();
        services.AddWorkspace(options);
        services.AddSingleton<Codewise.Cli.Shared.Authoring.ApplyArchitectureService>();
        services.AddSingleton<Codewise.Cli.Shared.Authoring.ApplySystemDesignService>();

        return services;
    }
}
