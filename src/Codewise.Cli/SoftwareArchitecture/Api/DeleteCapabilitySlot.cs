using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the DELETE capability-type slot endpoint to its use case.</summary>
public static class DeleteCapabilitySlotEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "/api/capability-types/{architectureId}/{capabilityTypeId}/slots/{slotId}",
            (string architectureId, string capabilityTypeId, string slotId,
                DeleteCapabilitySlot useCase) =>
            {
                useCase.Execute(new DeleteCapabilitySlotRequest(
                    architectureId, capabilityTypeId, slotId));
                return Results.NoContent();
            });
    }
}
