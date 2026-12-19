using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class DeleteModuleEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "/api/modules/{moduleId}",
            (string moduleId, DeleteModule useCase) => useCase.Execute(moduleId));
    }
}