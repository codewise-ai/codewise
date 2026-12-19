using Codewise.Model.BoundaryCatalog;

namespace Codewise.Infrastructure.BoundaryCatalog;

public sealed class BoundaryDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? ParentBoundaryId { get; init; }
    public List<string> Dependencies { get; init; } = [];

    public Boundary ToDomain()
    {
        var boundary = new Boundary(Id, Name, ParentBoundaryId);
        foreach (var dependency in Dependencies)
        {
            boundary.AddDependency(dependency);
        }

        return boundary;
    }

    public static BoundaryDocument FromDomain(Boundary boundary)
    {
        ArgumentNullException.ThrowIfNull(boundary);
        return new BoundaryDocument
        {
            Id = boundary.Id,
            Name = boundary.Name,
            ParentBoundaryId = boundary.ParentBoundaryId,
            Dependencies = boundary.Dependencies.ToList()
        };
    }
}
