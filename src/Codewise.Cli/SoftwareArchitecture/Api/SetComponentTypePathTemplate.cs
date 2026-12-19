
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the PUT component-type path template endpoint to its use case.</summary>
public static class SetComponentTypePathTemplateEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/path-template",
            (string architectureId, string layerId, string componentTypeId, SpecificationUpdate update,
                SetComponentTypePathTemplate useCase) =>
            {
                var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
                var setRequest = new SetComponentTypePathTemplateRequest(key, update);

                return useCase.Execute(setRequest);
            });
    }
}
