namespace Codewise.Application.ReadModel.Contracts;

/// <summary>
/// A module-local binding of a workspace boundary. Components reference this id; the target
/// boundary id carries the workspace-level hierarchy and dependency contract.
/// </summary>
public sealed class ArchitectureBoundaryBinding(
    string key,
    string id,
    string name,
    string targetBoundaryId)
    : ArchitectureModelItem(key, id, name, "BoundaryBinding")
{
    public string TargetBoundaryId { get; } = targetBoundaryId;
    public ArchitectureBoundary? Target { get; internal set; }
}
