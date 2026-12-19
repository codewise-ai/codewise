using Codewise.Application.Workspace.Ports;

namespace Codewise.Infrastructure.Workspace;

/// <summary>Validates the source directory and walks up the tree to find the project roots.</summary>
public sealed class RepositoryLayoutLocator : IProjectLayout
{
    private const string RepositoryFileName = "Codewise.slnx";

    public string EnsureSourceDirectory(string sourceDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        var sourcePath = Path.GetFullPath(sourceDirectory);
        if (!Directory.Exists(sourcePath))
        {
            throw new DirectoryNotFoundException($"Source directory does not exist: {sourcePath}");
        }

        return sourcePath;
    }

    public string FindRepositoryDirectory(string startingDirectory)
    {
        var fullPath = Path.GetFullPath(startingDirectory);
        for (var directory = new DirectoryInfo(fullPath); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, RepositoryFileName)))
            {
                return directory.FullName;
            }
        }

        return fullPath;
    }

    public string FindConfigurationDirectory(string startingDirectory)
    {
        var fullPath = Path.GetFullPath(startingDirectory);
        for (var directory = new DirectoryInfo(fullPath); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, YamlCodewiseConfigurationStore.ConfigurationFileName)))
            {
                return directory.FullName;
            }
        }

        throw new FileNotFoundException(
            $"Could not find {YamlCodewiseConfigurationStore.ConfigurationFileName}. Run 'codewise init' first.");
    }
}
