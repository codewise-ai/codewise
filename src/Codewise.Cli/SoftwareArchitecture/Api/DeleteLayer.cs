using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.SoftwareArchitecture.Api;

public static class DeleteLayerEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "/api/layers/{architectureId}/{layerId}",
            (string architectureId, string layerId, DeleteLayer useCase) =>
                useCase.Execute(new DeleteLayerRequest(architectureId, layerId)));
    }
}