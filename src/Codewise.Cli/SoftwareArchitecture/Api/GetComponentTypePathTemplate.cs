using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the GET component-type path template endpoint to its use case.</summary>
public static class GetComponentTypePathTemplateEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/path-template",
            (string architectureId, string layerId, string componentTypeId, GetComponentTypePathTemplate useCase) =>
            {
                var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
                var request = new GetComponentTypePathTemplateRequest(key);

                return useCase.Execute(request);
            });
    }
}
