using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public sealed record ComponentPreviewEndpointRequest(
    string? ModuleId,
    string? ComponentId,
    string? ComponentName,
    IReadOnlyDictionary<string, string>? PlaceholderValues,
    string? BoundaryBindingId = null);

/// <summary>Maps the component template preview endpoint used by capability slot previews.</summary>
public static class PreviewComponentEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}/preview",
            (
                string architectureId,
                string layerId,
                string componentTypeId,
                ComponentPreviewEndpointRequest request,
                PreviewSlotComponent useCase) =>
                useCase.Execute(new PreviewSlotComponentRequest(
                    architectureId,
                    layerId,
                    componentTypeId,
                    request.ModuleId,
                    request.ComponentId,
                    request.ComponentName,
                    request.PlaceholderValues,
                    request.BoundaryBindingId)));
    }
}
