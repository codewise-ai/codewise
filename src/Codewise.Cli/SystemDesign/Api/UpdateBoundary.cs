using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SystemDesign.Api;

/// <summary>The request payload of the boundary update endpoint.</summary>
public sealed record BoundaryUpdateRequest(
    string Name,
    IReadOnlyList<string>? Dependencies,
    string? ParentBoundaryId = null);

/// <summary>Maps the PUT boundary endpoint to its use case.</summary>
public static class UpdateBoundaryEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/boundaries/{boundaryId}",
            (string boundaryId, BoundaryUpdateRequest request, UpdateBoundary useCase) =>
            {
                var updateRequest = new UpdateBoundaryRequest(
                    boundaryId,
                    request.Name,
                    request.Dependencies,
                    request.ParentBoundaryId);

                return useCase.Execute(updateRequest);
            });
    }
}
