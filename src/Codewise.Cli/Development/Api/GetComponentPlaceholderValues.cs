using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

/// <summary>Maps the GET component placeholder values endpoint to its use case.</summary>
public static class GetComponentPlaceholderValuesEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/components/{moduleId}/{layerId}/{componentTypeId}/{componentId}/placeholder-values",
            (string moduleId, string layerId, string componentTypeId, string componentId,
                GetComponentPlaceholderValues useCase) =>
            {
                var componentKey = ComponentKey.Create(moduleId, layerId, componentTypeId, componentId);
                var request = new GetComponentPlaceholderValuesRequest(componentKey);

                return useCase.Execute(request);
            });
    }
}
