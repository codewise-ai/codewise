using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>The request payload of the slot update endpoint.</summary>
public sealed record CapabilitySlotUpdateRequest(
    bool Optional,
    string? ComponentTypeKey,
    IReadOnlyDictionary<string, string>? PlaceholderValues = null);

/// <summary>Maps the PUT capability-type slot endpoint to its use case.</summary>
public static class UpdateCapabilitySlotEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/capability-types/{architectureId}/{capabilityTypeId}/slots/{slotId}",
            (string architectureId, string capabilityTypeId, string slotId,
                CapabilitySlotUpdateRequest request, UpdateCapabilitySlot useCase) =>
                useCase.Execute(new UpdateCapabilitySlotRequest(
                    architectureId,
                    capabilityTypeId,
                    slotId,
                    request.Optional,
                    request.ComponentTypeKey,
                    request.PlaceholderValues)));
    }
}
