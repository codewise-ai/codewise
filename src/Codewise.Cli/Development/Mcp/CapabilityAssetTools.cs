using System.ComponentModel;
using Codewise.Cli.Shared.Mcp;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Development.Mcp;

/// <summary>
/// Read-only MCP access to a capability's asset package: its Markdown specification,
/// addressed by typed identifiers instead of raw keys.
/// </summary>
[McpServerToolType]
public sealed class CapabilityAssetTools
{
    [McpServerTool, Description(
        "Reads a capability's asset package: its Markdown specification. "
        + "Returns null when no specification exists.")]
    public static SpecificationAsset? ReadCapabilityAssets(
        [Description("Module identifier.")] string moduleId,
        [Description("Capability type identifier.")] string capabilityTypeId,
        [Description("Capability identifier, unique within the capability type.")] string capabilityId,
        GetSpecification query) =>
        SpecificationAssetReader.Read(
            query,
            CapabilityKey.Create(
                CapabilityTypeKey.Create(moduleId, capabilityTypeId), capabilityId).ToStorageKey());
}
