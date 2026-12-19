using Codewise.Application.Workspace.Contracts;
using Codewise.Application.Workspace.Ports;
using Codewise.Infrastructure.ArchitectureModel;

namespace Codewise.Infrastructure.Workspace;

public sealed class FileSystemProjectFileInventory : IProjectFileInventory
{
    private readonly string _projectDirectory;
    private readonly string? _excludedDirectory;
    private readonly StringComparison _pathComparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    /// <param name="projectDirectory">The workspace root that is enumerated.</param>
    /// <param name="excludedDirectory">
    /// The Codewise data directory. It is never part of the project's file inventory, even when
    /// ignored files are requested, because it holds model data rather than project sources.
    /// </param>
    public FileSystemProjectFileInventory(string projectDirectory, string? excludedDirectory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        _projectDirectory = Path.GetFullPath(projectDirectory);
        _excludedDirectory = string.IsNullOrWhiteSpace(excludedDirectory)
            ? null
            : Path.GetFullPath(excludedDirectory);
    }

    public string RootDirectory => _projectDirectory;

    public IReadOnlyList<ProjectFileEntry> EnumerateFiles(Func<string, bool> shouldVisitDirectory)
    {
        ArgumentNullException.ThrowIfNull(shouldVisitDirectory);
        var entries = new List<ProjectFileEntry>();
        Walk(string.Empty, entries, shouldVisitDirectory);
        entries.Sort(static (left, right) =>
            string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase));
        return entries;
    }

    private void Walk(
        string relativeDirectory,
        List<ProjectFileEntry> entries,
        Func<string, bool> shouldVisitDirectory)
    {
        var fullDirectory = relativeDirectory.Length == 0
            ? _projectDirectory
            : Path.Combine(_projectDirectory, relativeDirectory.Replace('/', Path.DirectorySeparatorChar));

        FileSystemInfo[] children;
        try
        {
            children = new DirectoryInfo(fullDirectory).GetFileSystemInfos("*", new EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = false,
                AttributesToSkip = FileAttributes.ReparsePoint
            });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
            return;
        }

        foreach (var child in children)
        {
            if ((child.Attributes & FileAttributes.ReparsePoint) != 0
                || IsExcluded(child.FullName))
            {
                continue;
            }

            var relativePath = relativeDirectory.Length == 0
                ? child.Name
                : $"{relativeDirectory}/{child.Name}";
            switch (child)
            {
                case DirectoryInfo when shouldVisitDirectory(relativePath):
                    Walk(relativePath, entries, shouldVisitDirectory);
                    break;
                case FileInfo file:
                    try
                    {
                        entries.Add(new ProjectFileEntry(relativePath.Replace('\\', '/'), file.Length));
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                    {
                        // A file that disappeared during the scan is not part of the workspace.
                    }

                    break;
            }
        }
    }

    private bool IsExcluded(string fullPath) =>
        _excludedDirectory is not null
        && (string.Equals(fullPath, _excludedDirectory, _pathComparison)
            || fullPath.StartsWith(
                _excludedDirectory.EndsWith(Path.DirectorySeparatorChar)
                    ? _excludedDirectory
                    : _excludedDirectory + Path.DirectorySeparatorChar,
                _pathComparison));
}
