using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the POST module endpoint to its use case.</summary>
public static class CreateModuleEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/modules",
            (CreateModuleRequest request, CreateModule useCase) => useCase.Execute(request));
    }
}
