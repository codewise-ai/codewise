using Codewise.Model.Shared;

namespace Codewise.Model.BoundaryCatalog;

public sealed class Boundary(
    string id,
    string name,
    string? parentBoundaryId = null) : DomainEntity(id, name)
{
    private readonly List<string> _dependencies = [];

    public string? ParentBoundaryId { get; private set; } = Normalize(parentBoundaryId);
    public IReadOnlyList<string> Dependencies => _dependencies;

    internal void Update(
        string name,
        IReadOnlyList<string> dependencies,
        string? parentBoundaryId)
    {
        Rename(name);
        ParentBoundaryId = Normalize(parentBoundaryId);
        _dependencies.Clear();
        _dependencies.AddRange(dependencies);
    }

    private static string? Normalize(string? parentBoundaryId) =>
        string.IsNullOrWhiteSpace(parentBoundaryId) ? null : parentBoundaryId.Trim();

    internal void AddDependency(string dependency) => _dependencies.Add(dependency);
}
