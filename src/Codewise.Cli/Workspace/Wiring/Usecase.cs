using Microsoft.Extensions.DependencyInjection;
using Codewise.Infrastructure.BoundaryCatalog;

namespace Codewise.Cli.Workspace.Wiring;

/// <summary>
/// Registers the workspace use cases and the adapters that serve them: layout discovery,
/// configuration, the model stores, the ignore policy and the project file inventory.
/// </summary>
internal static class WorkspaceUsecases
{
    public static IServiceCollection AddWorkspace(this IServiceCollection services, CodewiseServiceOptions options)
    {
        services.AddSingleton<IProjectLayout, RepositoryLayoutLocator>();
        services.AddSingleton<ICodewiseConfigurationStore, YamlCodewiseConfigurationStore>();
        services.AddSingleton<IArchitectureModelStore, JsonArchitectureStore>();
        services.AddSingleton<IBoundaryCatalogModelStore, JsonBoundaryCatalogStore>();
        services.AddSingleton<IIgnorePolicyFileStore, FileSystemIgnorePolicyFileStore>();
        services.AddSingleton<IProjectFileInventory>(
            _ => new FileSystemProjectFileInventory(options.ProjectDirectory, options.DataDirectory));
        services.AddSingleton<IWorkspaceStore>(
            _ => new FileWorkspaceStore(options.ProjectDirectory, options.DataDirectory));

        services.AddSingleton<GetSourceFileCoverage>();
        services.AddSingleton<InitializeWorkspace>();
        services.AddSingleton<OpenArchitectureWorkspace>();
        services.AddSingleton<VerifyArchitecture>();

        return services;
    }
}
