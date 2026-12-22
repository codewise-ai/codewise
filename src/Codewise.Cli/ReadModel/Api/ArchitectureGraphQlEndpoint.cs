using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

using Codewise.Cli.ReadModel.Contracts;

namespace Codewise.Cli.ReadModel.Api;

public static class ArchitectureGraphQlEndpoint
{
    private const string ArchitectureQuery = """
        {
          modules {
            id name key architectureId rootPath
            boundaries { id name key targetBoundaryId target { id name } }
            layers {
              id name key kind dependencies { id name kind }
              componentTypes {
                id name key kind isIncomplete requiresTemplate cardinality filePathTemplate baseComponentType { id name }
                placeholders { id name key valueType many fields { id name key valueType required many fields { id name valueType required many fields { id name valueType required many } } } }
                components { id name key boundaryBinding { id name targetBoundaryId } boundary { id name } sourceFile { path sha256 } placeholderValues { id sha256 } }
              }
            }
            capabilityTypes {
              id name key cardinality
              slots { id key optional componentType { id name key } placeholderValues { id content } }
              capabilities {
                id name key
                components { slotId componentId layerId boundaryId component { id name key } slot { id } layer { id name } }
              }
            }
          }
          boundaries { id name key parentBoundaryId dependencies { id name } }
        }
        """;

    private const string ArchitectureDefinitionsQuery = """
        {
          architectures {
            id name key
            layers {
              id name key kind
              dependencies { id name kind }
              componentTypes {
                id name key kind isIncomplete requiresTemplate cardinality filePathTemplate
                placeholders { id name key valueType many fields { id name valueType required many fields { id name valueType required many fields { id name valueType required many } } } }
              }
            }
            capabilityTypes { id name key cardinality slots { id key optional placeholderValues { id content } } }
          }
        }
        """;

    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/api/architecture", async (
            QueryArchitectureModel modelQuery,
            CancellationToken cancellationToken) => Results.Content(
            await modelQuery.Execute(new QueryArchitectureModelRequest(ArchitectureQuery), cancellationToken),
            "application/json"));

        api.MapGet("/api/architectures", async (
            QueryArchitectureModel modelQuery,
            CancellationToken cancellationToken) => Results.Content(
            await modelQuery.Execute(
                new QueryArchitectureModelRequest(ArchitectureDefinitionsQuery), cancellationToken),
            "application/json"));
    }
}
