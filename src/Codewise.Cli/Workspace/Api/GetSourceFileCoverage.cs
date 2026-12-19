using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Workspace.Api;

/// <summary>Maps the GET source file coverage endpoint to its use case.</summary>
public static class GetSourceFileCoverageEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/coverage",
            (bool? includeIgnored, GetSourceFileCoverage useCase) =>
            {
                // HTTP binding: the optional query flag maps to the application request's
                // non-nullable IncludeIgnored, whose false default is owned by the model.
                var request = new GetSourceFileCoverageRequest(includeIgnored ?? false);

                return useCase.Execute(request);
            });
    }
}
