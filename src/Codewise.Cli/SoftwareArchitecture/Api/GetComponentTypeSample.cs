using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the GET component-type sample endpoint to its use case.</summary>
public static class GetComponentTypeSampleEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/sample",
            (string architectureId, string layerId, string componentTypeId, GetComponentTypeSample useCase) =>
            {
                var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
                var request = new GetComponentTypeSampleRequest(key);

                return useCase.Execute(request);
            });
    }
}
