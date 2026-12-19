using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class CapabilityTypeEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        CreateCapabilityTypeEndpoint.Map(api);
        UpdateCapabilityTypeEndpoint.Map(api);
        CreateCapabilitySlotEndpoint.Map(api);
        UpdateCapabilitySlotEndpoint.Map(api);
        DeleteCapabilitySlotEndpoint.Map(api);
    }
}
