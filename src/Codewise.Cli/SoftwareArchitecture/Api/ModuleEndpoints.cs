using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class ModuleEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        CreateModuleEndpoint.Map(api);
        UpdateModuleRootEndpoint.Map(api);
        DeleteModuleEndpoint.Map(api);
    }
}
