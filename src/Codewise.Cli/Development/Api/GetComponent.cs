using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

/// <summary>Maps the GET component endpoint to its use case.</summary>
public static class GetComponentEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/components/{moduleId}/{layerId}/{componentTypeId}/{componentId}",
            (string moduleId, string layerId, string componentTypeId, string componentId, GetComponent useCase) =>
            {
                var request = new GetComponentRequest(moduleId, layerId, componentTypeId, componentId);

                return useCase.Execute(request);
            });
    }
}
