using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class CreateArchitectureEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/architectures",
            (CreateArchitectureRequest request, CreateArchitecture useCase) => useCase.Execute(request));
    }
}