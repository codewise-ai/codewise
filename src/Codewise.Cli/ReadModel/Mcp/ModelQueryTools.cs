using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Codewise.Cli.ReadModel.Mcp;

[McpServerToolType]
public sealed class ModelQueryTools
{
    [McpServerTool, Description(
        "Runs a read-only GraphQL query over the Codewise architecture model and returns JSON. "
        + "GraphQL introspection is allowed: query __schema or __type to discover every type, field, and argument. "
        + "Root fields are 'modules', 'boundaries' and 'architectures'. Attribute and reference names mirror the metamodel, and single-valued collection references "
        + "(layers, boundaries, capabilityTypes, componentTypes, placeholders, components, slots, capabilities) are returned as lists. "
        + "The optional id argument filters list items, e.g. { modules(id: \"billing\") { id name layers { id componentTypes { id kind components { id sourceFile { path } } } } } }. "
        + "Use the key field to address model items. "
        + "Invalid fields return an error that names the type the field was requested on.")]
    public static async Task<string> QueryModel(
        [Description("GraphQL query document.")] string query,
        QueryArchitectureModel modelQuery,
        CancellationToken cancellationToken = default) =>
        await modelQuery.Execute(new QueryArchitectureModelRequest(query), cancellationToken);
}
