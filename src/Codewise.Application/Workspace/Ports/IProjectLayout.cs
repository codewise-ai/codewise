namespace Codewise.Application.Workspace.Ports;

/// <summary>Validates and locates the directories of a Codewise-managed project.</summary>
public interface IProjectLayout
{
    /// <summary>Returns the full path of the source directory, failing when it does not exist.</summary>
    string EnsureSourceDirectory(string sourceDirectory);

    /// <summary>Walks up from the starting directory to the repository root.</summary>
    string FindRepositoryDirectory(string startingDirectory);

    /// <summary>Walks up from the starting directory to the initialized workspace.</summary>
    string FindConfigurationDirectory(string startingDirectory);
}
