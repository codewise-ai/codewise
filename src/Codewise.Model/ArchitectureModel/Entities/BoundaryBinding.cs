using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// A module-local instance of a workspace boundary. The binding owns the local identity and
/// display name; the target boundary id points at the workspace-level catalog entry. The
/// module hierarchy is not stored: it is derived from the target boundaries' own nesting.
/// Both parts of the local identity are editable: a module may rename the binding id and the
/// display name without touching the workspace catalog.
/// </summary>
public sealed class BoundaryBinding
{
    public BoundaryBinding(string id, string name, string targetBoundaryId)
    {
        Id = IdentifierSegment.Create(id, nameof(id)).Value;
        Rename(name);
        Retarget(targetBoundaryId);
    }

    public string Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string TargetBoundaryId { get; private set; } = string.Empty;

    internal void Update(string id, string name, string targetBoundaryId)
    {
        RenameId(id);
        Rename(name);
        Retarget(targetBoundaryId);
    }

    private void RenameId(string id) =>
        Id = IdentifierSegment.Create(id, nameof(id)).Value;

    private void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }

    private void Retarget(string targetBoundaryId)
    {
        TargetBoundaryId = IdentifierSegment.Create(
            targetBoundaryId, nameof(targetBoundaryId)).Value;
    }
}
