using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SystemDesign.Api;

/// <summary>Maps the POST boundary endpoint to its use case.</summary>
public static class CreateBoundaryEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/boundaries",
            (CreateBoundaryRequest request, CreateBoundary useCase) => useCase.Execute(request));
    }
}
