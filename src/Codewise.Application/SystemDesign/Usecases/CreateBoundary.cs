using Codewise.Model.BoundaryCatalog;

namespace Codewise.Application.SystemDesign.Usecases;

public sealed record CreateBoundaryRequest(
    string BoundaryId,
    string Name,
    string? ParentBoundaryId = null);

public sealed class CreateBoundary(IBoundaryCatalogRepository boundaries)
{
    public BoundaryDetails Execute(CreateBoundaryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var catalog = boundaries.Load();
        var boundary = new Boundary(
            request.BoundaryId,
            request.Name,
            request.ParentBoundaryId);
        catalog.Add(boundary);
        boundaries.Save(catalog);
        return BoundaryDetailsMapper.ToDetails(catalog, boundary);
    }
}
