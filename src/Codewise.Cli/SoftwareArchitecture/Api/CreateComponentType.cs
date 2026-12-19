using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

/// <summary>Maps the POST component-type endpoint to its use case.</summary>
public static class CreateComponentTypeEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/component-types",
            (CreateComponentTypeRequest request, CreateComponentType useCase) => useCase.Execute(request));
    }
}
