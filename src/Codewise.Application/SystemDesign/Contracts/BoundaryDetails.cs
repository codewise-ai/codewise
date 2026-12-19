using BoundaryCatalogModel = Codewise.Model.BoundaryCatalog.BoundaryCatalog;
using BoundaryEntity = Codewise.Model.BoundaryCatalog.Boundary;

namespace Codewise.Application.SystemDesign.Contracts;

public sealed record BoundaryDetails(
    string BoundaryId,
    string Name,
    string? ParentBoundaryId,
    IReadOnlyList<BoundaryDependency> Dependencies,
    IReadOnlyList<BoundaryDependency> EffectiveDependencies);

internal static class BoundaryDetailsMapper
{
    public static BoundaryDetails ToDetails(BoundaryCatalogModel catalog, BoundaryEntity boundary)
    {
        var dependencies = boundary.Dependencies
            .Select(id => BoundaryDependencyMapper.From(catalog.Find(id)))
            .ToArray();
        var effectiveDependencies = catalog.EffectiveDependencies(boundary.Id)
            .Select(BoundaryDependencyMapper.From)
            .ToArray();

        return new BoundaryDetails(
            boundary.Id,
            boundary.Name,
            boundary.ParentBoundaryId,
            dependencies,
            effectiveDependencies);
    }
}
