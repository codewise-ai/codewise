using System.ComponentModel;
using Codewise.Cli.Shared.Mcp;
using ModelContextProtocol.Server;

namespace Codewise.Cli.SoftwareArchitecture.Mcp;

/// <summary>
/// Read-only MCP access to the architecture design asset packages: the Markdown specification
/// of capability types and their slots, addressed by typed identifiers instead of raw keys.
/// </summary>
[McpServerToolType]
public sealed class CapabilityTypeAssetTools
{
    [McpServerTool, Description(
        "Reads a capability type's asset package: its Markdown specification. "
        + "Returns null when no specification exists.")]
    public static SpecificationAsset? ReadCapabilityTypeAssets(
        [Description("Architecture identifier.")] string architectureId,
        [Description("Capability type identifier.")] string capabilityTypeId,
        GetSpecification query) =>
        SpecificationAssetReader.Read(
            query, CapabilityTypeKey.Create(architectureId, capabilityTypeId).ToStorageKey());

    [McpServerTool, Description(
        "Reads a capability slot's asset package: its Markdown specification. "
        + "Returns null when no specification exists.")]
    public static SpecificationAsset? ReadCapabilitySlotAssets(
        [Description("Architecture identifier.")] string architectureId,
        [Description("Capability type identifier.")] string capabilityTypeId,
        [Description("Slot identifier declared by the capability type.")] string slotId,
        GetSpecification query) =>
        SpecificationAssetReader.Read(
            query,
            CapabilitySlotKey.Create(
                CapabilityTypeKey.Create(architectureId, capabilityTypeId), slotId).ToStorageKey());
}
