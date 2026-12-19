using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the GET component-type context endpoint to its use case.</summary>
public static class GetComponentTypeContextEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/templates",
            (string architectureId, string layerId, string componentTypeId, GetComponentTypeContext useCase) =>
            {
                var request = new GetComponentTypeContextRequest(architectureId, layerId, componentTypeId);

                return useCase.Execute(request);
            });
    }
}
