namespace Codewise.Application.Workspace.Usecases;

public sealed record InitializeWorkspaceRequest(string SourceDirectory, int Port, string CodewiseDirectory);

public sealed record InitializeWorkspaceResult(
    string SourceDirectory,
    string ConfigurationPath,
    CodewiseConfiguration Configuration);

/// <summary>
/// Runs the once-only workspace initialization: validates the settings, persists the
/// configuration and creates the data directory content (empty architecture model and the
/// default ignore policy file).
/// </summary>
public sealed class InitializeWorkspace(
    IProjectLayout layout,
    ICodewiseConfigurationStore configurations,
    IArchitectureModelStore models,
    IBoundaryCatalogModelStore boundaries,
    IIgnorePolicyFileStore ignorePolicies)
{
    public InitializeWorkspaceResult Execute(InitializeWorkspaceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.CodewiseDirectory);
        ValidatePort(request.Port, nameof(request.Port));

        var sourcePath = layout.EnsureSourceDirectory(request.SourceDirectory);
        var configuration = new CodewiseConfiguration(request.Port, request.CodewiseDirectory);
        if (configurations.Exists(sourcePath))
        {
            throw new InvalidOperationException(
                $"Codewise is already initialized in '{sourcePath}'. Initialization can only be run once.");
        }

        configurations.WriteNew(sourcePath, configuration);
        var dataDirectory = Path.Combine(sourcePath, configuration.CodewiseDirectory);
        models.CreateEmpty(dataDirectory);
        boundaries.CreateEmpty(dataDirectory);
        ignorePolicies.EnsureDefault(dataDirectory, configuration.CodewiseDirectory);
        return new(sourcePath, configurations.GetConfigurationPath(sourcePath), configuration);
    }

    private static void ValidatePort(int port, string parameterName)
    {
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Port must be between 1 and 65535.");
        }
    }
}
