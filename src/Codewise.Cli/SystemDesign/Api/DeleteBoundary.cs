using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SystemDesign.Api;

public static class DeleteBoundaryEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "/api/boundaries/{boundaryId}",
            (string boundaryId, DeleteBoundary useCase) => useCase.Execute(boundaryId));
    }
}