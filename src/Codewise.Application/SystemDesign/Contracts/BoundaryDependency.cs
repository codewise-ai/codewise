using BoundaryEntity = Codewise.Model.BoundaryCatalog.Boundary;

namespace Codewise.Application.SystemDesign.Contracts;

public sealed record BoundaryDependency(string Id, string Name);

internal static class BoundaryDependencyMapper
{
    public static BoundaryDependency From(BoundaryEntity boundary) =>
        new(boundary.Id, boundary.Name);
}
