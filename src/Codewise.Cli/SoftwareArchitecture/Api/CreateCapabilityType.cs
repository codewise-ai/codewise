using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the POST capability-type endpoint to its use case.</summary>
public static class CreateCapabilityTypeEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/capability-types",
            (CreateCapabilityTypeRequest request, CreateCapabilityType useCase) =>
                useCase.Execute(request));
    }
}
