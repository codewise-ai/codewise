
using Codewise.Infrastructure.ArchitectureModel;

using Codewise.Application.Workspace.Ports;
using Codewise.Model.WorkspaceModel;

using WorkspaceAggregate = Codewise.Model.WorkspaceModel.Workspace;

namespace Codewise.Infrastructure.Workspace;

/// <summary>Loads the workspace aggregate from the project and data directories.</summary>
public sealed class FileWorkspaceStore : IWorkspaceStore
{
    private readonly string _root;
    private readonly string _dataDirectory;
    private readonly bool _caseSensitive;

    public FileWorkspaceStore(string projectDirectory, string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        _root = Path.GetFullPath(projectDirectory);
        _dataDirectory = Path.GetFullPath(dataDirectory);
        _caseSensitive = !OperatingSystem.IsWindows();
    }

    public WorkspaceAggregate Read()
    {
        var ignorePath = Path.Combine(_dataDirectory, SourceFileIgnoreDefaults.FileName);
        var exists = File.Exists(ignorePath);
        var dataRelative = Path.GetRelativePath(_root, _dataDirectory).Replace('\\', '/');
        var content = exists
            ? File.ReadAllText(ignorePath)
            : SourceFileIgnoreDefaults.Create(dataRelative);
        return WorkspaceAggregate.Create(_root, _dataDirectory, exists, content, _caseSensitive);
    }
}
