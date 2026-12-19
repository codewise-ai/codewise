
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the PUT component-type content template endpoint to its use case.</summary>
public static class SetComponentTypeContentTemplateEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/content-template",
            (string architectureId, string layerId, string componentTypeId, SpecificationUpdate update,
                SetComponentTypeContentTemplate useCase) =>
            {
                var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
                var setRequest = new SetComponentTypeContentTemplateRequest(key, update);

                return useCase.Execute(setRequest);
            });
    }
}
