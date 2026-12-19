using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class LayerEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        CreateLayerEndpoint.Map(api);
        GetLayerEndpoint.Map(api);
        UpdateLayerEndpoint.Map(api);
        DeleteLayerEndpoint.Map(api);
    }
}