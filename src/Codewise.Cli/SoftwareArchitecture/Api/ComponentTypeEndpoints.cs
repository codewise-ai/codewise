using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class ComponentTypeEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        CreateComponentTypeEndpoint.Map(api);
        GetComponentTypeEndpoint.Map(api);
        UpdateComponentTypeEndpoint.Map(api);
        DeleteComponentTypeEndpoint.Map(api);
        GetComponentTypeContextEndpoint.Map(api);
        GetComponentTypeContentTemplateEndpoint.Map(api);
        SetComponentTypeContentTemplateEndpoint.Map(api);
        GetComponentTypePathTemplateEndpoint.Map(api);
        SetComponentTypePathTemplateEndpoint.Map(api);
        GetComponentTypeSampleEndpoint.Map(api);
        SetComponentTypeSampleEndpoint.Map(api);
        PreviewComponentEndpoint.Map(api);
    }
}