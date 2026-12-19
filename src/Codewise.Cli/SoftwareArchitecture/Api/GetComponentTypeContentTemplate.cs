using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the GET component-type content template endpoint to its use case.</summary>
public static class GetComponentTypeContentTemplateEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/content-template",
            (string architectureId, string layerId, string componentTypeId, GetComponentTypeContentTemplate useCase) =>
            {
                var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
                var request = new GetComponentTypeContentTemplateRequest(key);

                return useCase.Execute(request);
            });
    }
}
