using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

/// <summary>The request payload of the capability write endpoint.</summary>
public sealed record CapabilityComponentWriteRequest(
    string SlotId,
    string ComponentId,
    string LayerId,
    string BoundaryId);

public sealed record CapabilityWriteRequest(
    string Name,
    IReadOnlyList<CapabilityComponentWriteRequest>? Components);

/// <summary>Maps the PUT capability endpoint to its create-or-update use case.</summary>
public static class SetCapabilityEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/capabilities/{moduleId}/{capabilityTypeId}/{capabilityId}",
            (string moduleId, string capabilityTypeId, string capabilityId,
                CapabilityWriteRequest request, SetCapability useCase) =>
                useCase.Execute(new SetCapabilityRequest(
                    moduleId,
                    capabilityTypeId,
                    capabilityId,
                    request.Name,
                    (request.Components ?? [])
                        .Select(component => new CapabilityComponentInput(
                            component.SlotId,
                            component.ComponentId,
                            component.LayerId,
                            component.BoundaryId))
                        .ToArray())));
    }
}
