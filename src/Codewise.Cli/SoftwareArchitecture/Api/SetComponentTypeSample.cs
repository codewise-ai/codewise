
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the PUT component-type sample endpoint to its use case.</summary>
public static class SetComponentTypeSampleEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/sample",
            (string architectureId, string layerId, string componentTypeId, SpecificationUpdate update,
                SetComponentTypeSample useCase) =>
            {
                var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
                var setRequest = new SetComponentTypeSampleRequest(key, update);

                return useCase.Execute(setRequest);
            });
    }
}
