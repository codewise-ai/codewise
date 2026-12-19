using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>The request payload of the architecture rename endpoint.</summary>
public sealed record RenameArchitectureRequest(string Name);

/// <summary>Maps the PUT architecture endpoint to its use case.</summary>
public static class UpdateArchitectureEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/architectures/{architectureId}",
            (string architectureId, RenameArchitectureRequest request, UpdateArchitecture useCase) =>
                useCase.Execute(new UpdateArchitectureRequest(architectureId, request.Name)));
    }
}
