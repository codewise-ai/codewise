
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

/// <summary>Maps the PUT placeholder value endpoint to its use case.</summary>
public static class SetPlaceholderValueEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/placeholder-values/{moduleId}/{layerId}/{componentTypeId}/{componentId}/{placeholderId}",
            (string moduleId, string layerId, string componentTypeId, string componentId,
                string placeholderId, SpecificationUpdate update, SetPlaceholderValue useCase) =>
            {
                var componentKey = ComponentKey.Create(moduleId, layerId, componentTypeId, componentId);
                var valueKey = PlaceholderValueKey.Create(componentKey, placeholderId);
                var setRequest = new SetPlaceholderValueRequest(valueKey, update);

                return useCase.Execute(setRequest);
            });
    }
}
