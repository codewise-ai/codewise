using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the GET layer endpoint to its use case.</summary>
public static class GetLayerEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/layers/{architectureId}/{layerId}",
            (string architectureId, string layerId, GetLayer useCase) =>
            {
                var request = new GetLayerRequest(architectureId, layerId);

                return useCase.Execute(request);
            });
    }
}
