using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class ArchitectureEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        CreateArchitectureEndpoint.Map(api);
        UpdateArchitectureEndpoint.Map(api);
    }
}