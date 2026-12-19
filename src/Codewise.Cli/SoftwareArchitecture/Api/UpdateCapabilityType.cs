using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>The request payload of the capability-type update endpoint.</summary>
public sealed record CapabilityTypeUpdateRequest(string Name, string? Cardinality = null);

/// <summary>Maps the PUT capability-type endpoint to its use case.</summary>
public static class UpdateCapabilityTypeEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/capability-types/{architectureId}/{capabilityTypeId}",
            (string architectureId, string capabilityTypeId,
                CapabilityTypeUpdateRequest request, UpdateCapabilityType useCase) =>
                useCase.Execute(new UpdateCapabilityTypeRequest(
                    architectureId,
                    capabilityTypeId,
                    request.Name,
                    request.Cardinality)));
    }
}
