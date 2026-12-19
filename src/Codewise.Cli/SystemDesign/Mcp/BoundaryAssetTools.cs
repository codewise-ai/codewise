using System.ComponentModel;
using Codewise.Cli.Shared.Mcp;
using Codewise.Model.BoundaryCatalog;
using ModelContextProtocol.Server;

namespace Codewise.Cli.SystemDesign.Mcp;

/// <summary>Read-only MCP access to a boundary's asset package: its specification.</summary>
[McpServerToolType]
public sealed class BoundaryAssetTools
{
    [McpServerTool, Description(
        "Reads a boundary's asset package: its Markdown specification. "
        + "Returns null when no specification exists. Write it with write_specification.")]
    public static SpecificationAsset? ReadBoundaryAssets(
        [Description("Boundary identifier.")] string boundaryId,
        GetSpecification query) =>
        SpecificationAssetReader.Read(query, BoundaryKey.Create(boundaryId).ToStorageKey());
}
