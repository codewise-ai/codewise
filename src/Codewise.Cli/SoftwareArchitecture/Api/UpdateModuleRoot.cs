using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>The request payload of the module root endpoint.</summary>
public sealed record UpdateModuleRootPayload(string? RootPath);

/// <summary>Maps the PUT module root endpoint to its use case.</summary>
public static class UpdateModuleRootEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "/api/modules/{moduleId}/root",
            (string moduleId, UpdateModuleRootPayload request, UpdateModuleRoot useCase) =>
                useCase.Execute(new UpdateModuleRootRequest(moduleId, request.RootPath)));
    }
}
