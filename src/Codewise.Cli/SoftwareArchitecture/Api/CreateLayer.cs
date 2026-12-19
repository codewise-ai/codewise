using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the POST layer endpoint to its use case.</summary>
public static class CreateLayerEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/layers",
            (CreateLayerRequest request, CreateLayer useCase) => useCase.Execute(request));
    }
}
