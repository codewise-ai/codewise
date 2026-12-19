using Codewise.Application.Workspace.Contracts;

namespace Codewise.Application.Workspace.Ports;

/// <summary>Lists project files without deciding which of them are in scope.</summary>
public interface IProjectFileInventory
{
    string RootDirectory { get; }

    /// <summary>
    /// Enumerates files below the project root. <paramref name="shouldVisitDirectory"/>
    /// receives project-relative directory paths so callers can skip ignored subtrees.
    /// </summary>
    IReadOnlyList<ProjectFileEntry> EnumerateFiles(Func<string, bool> shouldVisitDirectory);
}
