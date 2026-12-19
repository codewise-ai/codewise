using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class DeleteComponentTypeEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "/api/component-types/{architectureId}/{layerId}/{componentTypeId}",
            (string architectureId, string layerId, string componentTypeId, DeleteComponentType useCase) =>
                useCase.Execute(new DeleteComponentTypeRequest(architectureId, layerId, componentTypeId)));
    }
}