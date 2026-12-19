using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SystemDesign.Api;

/// <summary>Maps the GET boundary endpoint to its use case.</summary>
public static class GetBoundaryEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/boundaries/{boundaryId}",
            (string boundaryId, GetBoundary useCase) =>
                useCase.Execute(new GetBoundaryRequest(boundaryId)));
    }
}
