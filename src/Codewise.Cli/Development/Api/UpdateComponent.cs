using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

/// <summary>The request payload of the component update endpoint.</summary>
public sealed record ComponentUpdateRequest(
    string Name,
    string BoundaryBindingId);

/// <summary>Maps the PUT component endpoint to its use case.</summary>
public static class UpdateComponentEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/components/{moduleId}/{layerId}/{componentTypeId}/{componentId}",
            (string moduleId, string layerId, string componentTypeId, string componentId,
                ComponentUpdateRequest request, UpdateComponent useCase) =>
            {
                var updateRequest = new UpdateComponentRequest(
                    moduleId,
                    layerId,
                    componentTypeId,
                    componentId,
                    request.Name,
                    request.BoundaryBindingId);

                return useCase.Execute(updateRequest);
            });
    }
}
