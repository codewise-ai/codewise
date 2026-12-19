using Codewise.Model.BoundaryCatalog;

namespace Codewise.Application.SystemDesign.Usecases;

public sealed record GetBoundaryRequest(string BoundaryId);

public sealed class GetBoundary(IBoundaryCatalogRepository boundaries)
{
    public BoundaryDetails Execute(GetBoundaryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var catalog = boundaries.Read();
        return BoundaryDetailsMapper.ToDetails(catalog, catalog.Find(request.BoundaryId));
    }
}
