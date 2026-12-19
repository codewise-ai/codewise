using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>The request payload of the slot create endpoint.</summary>
public sealed record CapabilitySlotCreateRequest(
    string SlotId,
    bool Optional,
    string? ComponentTypeKey,
    IReadOnlyDictionary<string, string>? PlaceholderValues = null);

/// <summary>Maps the POST capability-type slot endpoint to its use case.</summary>
public static class CreateCapabilitySlotEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/capability-types/{architectureId}/{capabilityTypeId}/slots",
            (string architectureId, string capabilityTypeId, CapabilitySlotCreateRequest request,
                CreateCapabilitySlot useCase) =>
                useCase.Execute(new CreateCapabilitySlotRequest(
                    architectureId,
                    capabilityTypeId,
                    request.SlotId,
                    request.Optional,
                    request.ComponentTypeKey,
                    request.PlaceholderValues)));
    }
}
