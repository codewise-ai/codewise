using System.ComponentModel;
using Codewise.Cli.Shared.Mcp;
using ModelContextProtocol.Server;

namespace Codewise.Cli.SoftwareArchitecture.Mcp;

/// <summary>Read-only MCP access to a module's asset package: its specification.</summary>
[McpServerToolType]
public sealed class ModuleAssetTools
{
    [McpServerTool, Description(
        "Reads a module's asset package: its Markdown specification. "
        + "Returns null when no specification exists. Write it with write_specification.")]
    public static SpecificationAsset? ReadModuleAssets(
        [Description("Module identifier.")] string moduleId,
        GetSpecification query) =>
        SpecificationAssetReader.Read(query, ModuleKey.Create(moduleId).ToStorageKey());
}
