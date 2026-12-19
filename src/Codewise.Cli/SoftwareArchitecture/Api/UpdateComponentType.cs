using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>The request payload of the component type update endpoint.</summary>
public sealed record ComponentTypeUpdateRequest(
    string Name,
    string Kind,
    string? BaseComponentTypeKey,
    IReadOnlyList<DeclaredPlaceholder>? Placeholders,
    bool? RequiresTemplate = null,
    string? Cardinality = null);

/// <summary>Maps the PUT component-type endpoint to its use case.</summary>
public static class UpdateComponentTypeEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}",
            (string architectureId, string layerId, string componentTypeId, ComponentTypeUpdateRequest request,
                UpdateComponentType useCase) =>
            {
                var updateRequest = new UpdateComponentTypeRequest(
                    architectureId,
                    layerId,
                    componentTypeId,
                    request.Name,
                    request.Kind,
                    request.BaseComponentTypeKey,
                    request.Placeholders,
                    request.RequiresTemplate,
                    request.Cardinality);

                return useCase.Execute(updateRequest);
            });
    }
}
