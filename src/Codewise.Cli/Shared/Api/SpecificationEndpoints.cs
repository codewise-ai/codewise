using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Codewise.Cli.Shared.Api;

/// <summary>
/// The single specification API. Every model item is addressed by its model key, the stable
/// identity exposed by GraphQL, so one endpoint pair serves all concepts. The shared use cases
/// own the read/write contract and the storage layout stays behind the port.
/// </summary>
public static class SpecificationEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/specifications/{**key}",
            (string key, GetSpecification useCase) =>
                useCase.Execute(new GetSpecificationRequest(key)));

        app.MapPut(
            "/api/specifications/{**key}",
            (string key, SpecificationUpdate update, SetSpecification useCase) =>
                useCase.Execute(new SetSpecificationRequest(key, update)));
    }
}
