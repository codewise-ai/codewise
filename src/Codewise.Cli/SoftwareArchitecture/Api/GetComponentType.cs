using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the GET component-type endpoint to its use case.</summary>
public static class GetComponentTypeEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}",
            (string architectureId, string layerId, string componentTypeId, GetComponentType useCase) =>
            {
                var request = new GetComponentTypeRequest(architectureId, layerId, componentTypeId);

                return useCase.Execute(request);
            });
    }
}
