namespace Codewise.Application.Workspace.Usecases;

public sealed record OpenArchitectureWorkspaceRequest(string? SourceDirectory, string StartingDirectory);

/// <summary>
/// Everything the long-running hosts need to serve a workspace: the resolved source
/// directory, the data directory, the loaded configuration and a repository that is
/// ready to use.
/// </summary>
public sealed record ArchitectureWorkspace(
    string SourceDirectory,
    string DataDirectory,
    CodewiseConfiguration Configuration,
    IModuleRepository Repository,
    IBoundaryCatalogRepository BoundaryCatalogRepository);

/// <summary>
/// Opens the workspace for the web and MCP hosts: resolves the source directory, loads the
/// configuration and returns the model repositories, creating an empty workspace with the
/// default configuration when the source directory is not initialized yet and empty models
/// when they do not exist.
/// </summary>
public sealed class OpenArchitectureWorkspace(
    IProjectLayout layout,
    ICodewiseConfigurationStore configurations,
    IArchitectureModelStore models,
    IBoundaryCatalogModelStore boundaries,
    InitializeWorkspace initializeWorkspace)
{
    public ArchitectureWorkspace Execute(OpenArchitectureWorkspaceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sourcePath = ResolveSourceDirectory(request);
        EnsureInitialized(sourcePath);
        var configuration = configurations.Read(sourcePath);
        var dataDirectory = Path.GetFullPath(Path.Combine(sourcePath, configuration.CodewiseDirectory));
        var repository = models.OpenOrCreate(dataDirectory);
        var boundaryCatalogRepository = boundaries.OpenOrCreate(dataDirectory);
        return new(
            sourcePath,
            dataDirectory,
            configuration,
            repository,
            boundaryCatalogRepository);
    }

    private string ResolveSourceDirectory(OpenArchitectureWorkspaceRequest request)
    {
        if (request.SourceDirectory is not null)
        {
            return layout.EnsureSourceDirectory(request.SourceDirectory);
        }

        try
        {
            return layout.FindConfigurationDirectory(request.StartingDirectory);
        }
        catch (FileNotFoundException)
        {
            return layout.FindRepositoryDirectory(request.StartingDirectory);
        }
    }

    private void EnsureInitialized(string sourcePath)
    {
        if (configurations.Exists(sourcePath))
        {
            return;
        }

        try
        {
            initializeWorkspace.Execute(new(
                sourcePath,
                CodewiseConfiguration.DefaultPort,
                CodewiseConfiguration.DefaultCodewiseDirectory));
        }
        catch (InvalidOperationException) when (configurations.Exists(sourcePath))
        {
            // Another host initialized the same workspace concurrently; use its configuration.
        }
    }
}
