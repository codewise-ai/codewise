using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>How a registered or expected workspace file relates to the architecture.</summary>
public enum WorkspaceFileStatus
{
    Controlled,
    Drifted,
    Unverified,
    Unregistered
}
