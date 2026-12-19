namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureBoundary(
    string key,
    string id,
    string name,
    string? parentBoundaryId)
    : ArchitectureModelItem(key, id, name, "Boundary")
{
    public string? ParentBoundaryId { get; } = parentBoundaryId;
    public IReadOnlyList<ArchitectureBoundary> Dependencies { get; internal set; } = [];
}
