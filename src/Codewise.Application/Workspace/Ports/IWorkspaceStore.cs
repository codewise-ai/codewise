
using WorkspaceAggregate = Codewise.Model.WorkspaceModel.Workspace;

namespace Codewise.Application.Workspace.Ports;

/// <summary>Loads the workspace aggregate: root, data directory, and ignore policy.</summary>
public interface IWorkspaceStore
{
    WorkspaceAggregate Read();
}
