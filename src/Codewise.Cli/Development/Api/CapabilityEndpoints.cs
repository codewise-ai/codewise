using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

public static class CapabilityEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        SetCapabilityEndpoint.Map(api);
    }
}