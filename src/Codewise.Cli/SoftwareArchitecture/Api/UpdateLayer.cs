using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>The request payload of the layer update endpoint.</summary>
public sealed record LayerUpdateRequest(
    string Name,
    string? Kind,
    IReadOnlyList<string>? Dependencies);

/// <summary>Maps the PUT layer endpoint to its use case.</summary>
public static class UpdateLayerEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/layers/{architectureId}/{layerId}",
            (string architectureId, string layerId, LayerUpdateRequest request, UpdateLayer useCase) =>
            {
                var updateRequest = new UpdateLayerRequest(
                    architectureId,
                    layerId,
                    request.Name,
                    request.Kind,
                    request.Dependencies);

                return useCase.Execute(updateRequest);
            });
    }
}
