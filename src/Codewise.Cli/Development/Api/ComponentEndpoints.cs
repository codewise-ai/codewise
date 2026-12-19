using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Development.Api;

public static class ComponentEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        GetComponentEndpoint.Map(api);
        UpdateComponentEndpoint.Map(api);
        GetComponentPlaceholderValuesEndpoint.Map(api);
        GetPlaceholderValueEndpoint.Map(api);
        SetPlaceholderValueEndpoint.Map(api);
    }
}