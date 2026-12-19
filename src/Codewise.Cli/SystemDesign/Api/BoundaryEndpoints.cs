using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SystemDesign.Api;

public static class BoundaryEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        CreateBoundaryEndpoint.Map(api);
        GetBoundaryEndpoint.Map(api);
        UpdateBoundaryEndpoint.Map(api);
        DeleteBoundaryEndpoint.Map(api);
        BoundaryBindingEndpoints.Map(api);
    }
}