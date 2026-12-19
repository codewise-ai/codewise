using Codewise.Model.BoundaryCatalog;

namespace Codewise.Application.SystemDesign.Usecases;

public sealed record UpdateBoundaryRequest(
    string BoundaryId,
    string Name,
    IReadOnlyList<string>? Dependencies = null,
    string? ParentBoundaryId = null);

public sealed class UpdateBoundary(IBoundaryCatalogRepository boundaries)
{
    public BoundaryDetails Execute(UpdateBoundaryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var catalog = boundaries.Load();
        catalog.Update(
            request.BoundaryId,
            request.Name,
            request.Dependencies ?? [],
            request.ParentBoundaryId);
        boundaries.Save(catalog);
        return BoundaryDetailsMapper.ToDetails(catalog, catalog.Find(request.BoundaryId));
    }
}
