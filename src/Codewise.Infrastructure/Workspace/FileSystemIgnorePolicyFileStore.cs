using Codewise.Application.Workspace.Ports;

using Codewise.Model.WorkspaceModel;

namespace Codewise.Infrastructure.Workspace;

/// <summary>Creates the default ignore policy file inside the workspace data directory.</summary>
public sealed class FileSystemIgnorePolicyFileStore : IIgnorePolicyFileStore
{
    public void EnsureDefault(string dataDirectory, string codewiseDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(codewiseDirectory);
        Directory.CreateDirectory(dataDirectory);
        var ignorePath = Path.Combine(dataDirectory, SourceFileIgnoreDefaults.FileName);
        if (!File.Exists(ignorePath))
        {
            File.WriteAllText(ignorePath, SourceFileIgnoreDefaults.Create(codewiseDirectory));
        }
    }
}
