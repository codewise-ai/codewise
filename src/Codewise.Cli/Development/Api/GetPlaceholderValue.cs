using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

/// <summary>Maps the GET placeholder value endpoint to its use case.</summary>
public static class GetPlaceholderValueEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/placeholder-values/{moduleId}/{layerId}/{componentTypeId}/{componentId}/{placeholderId}",
            (string moduleId, string layerId, string componentTypeId, string componentId,
                string placeholderId, GetPlaceholderValue useCase) =>
            {
                var componentKey = ComponentKey.Create(moduleId, layerId, componentTypeId, componentId);
                var valueKey = PlaceholderValueKey.Create(componentKey, placeholderId);
                var request = new GetPlaceholderValueRequest(valueKey);

                return useCase.Execute(request);
            });
    }
}
