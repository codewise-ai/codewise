using System.ComponentModel;
using Codewise.Cli.Shared.Mcp;
using ModelContextProtocol.Server;

namespace Codewise.Cli.SoftwareArchitecture.Mcp;

/// <summary>Read-only MCP access to a layer's asset package: its specification.</summary>
[McpServerToolType]
public sealed class LayerAssetTools
{
    [McpServerTool, Description(
        "Reads a layer's asset package: its Markdown specification. "
        + "Returns null when no specification exists. Write it with write_specification.")]
    public static SpecificationAsset? ReadLayerAssets(
        [Description("Module identifier.")] string moduleId,
        [Description("Layer identifier.")] string layerId,
        GetSpecification query) =>
        SpecificationAssetReader.Read(query, LayerKey.Create(moduleId, layerId).ToStorageKey());
}
