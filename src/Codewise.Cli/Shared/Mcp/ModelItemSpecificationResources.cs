using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Shared.Mcp;

/// <summary>
/// Read-only MCP access to model item specification sidecars. Specifications are optional
/// Markdown documentation; agents write them through <c>write_specification</c> and users
/// edit them in the UI or the HTTP API.
/// </summary>
[McpServerResourceType]
public sealed class ModelItemSpecificationResources
{
    [McpServerResource(UriTemplate = "codewise://specifications/{+key}", Name = "Model item specification", MimeType = "text/markdown")]
    [Description("Reads a model item's Markdown specification using the key returned by GraphQL. The resource is absent when no sidecar exists.")]
    public static string ReadModelItemSpecification(
        string key,
        GetSpecification query)
    {
        var asset = SpecificationAssetReader.Read(query, key)
            ?? throw new FileNotFoundException($"No specification exists for '{key}'.");
        return asset.Content;
    }
}
