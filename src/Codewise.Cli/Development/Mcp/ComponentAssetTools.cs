using System.ComponentModel;
using Codewise.Cli.Shared.Mcp;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Development.Mcp;

/// <summary>
/// The aggregated asset package of one component, assembled by the delivery: its Markdown
/// specification plus the current canonical YAML of every stored placeholder value.
/// </summary>
public sealed record ComponentAsset(
    string? Specification,
    string? SpecificationSha256,
    IReadOnlyDictionary<string, string> PlaceholderValues);

/// <summary>
/// Read-only MCP access to a component's asset package. The specification is written through
/// <c>write_specification</c>; placeholder values are the agent's own data, written through the
/// dedicated value tools.
/// </summary>
[McpServerToolType]
public sealed class ComponentAssetTools
{
    [McpServerTool, Description(
        "Reads a component's asset package in one call: its Markdown specification and the current canonical YAML of every stored "
        + "placeholder value, keyed by placeholder id. The specification is null when none exists.")]
    public static ComponentAsset ReadComponentAssets(
        [Description("Module identifier.")] string moduleId,
        [Description("Layer identifier.")] string layerId,
        [Description("Component type identifier.")] string componentTypeId,
        [Description("Component identifier, unique within its component type.")] string componentId,
        IModuleRepository modules,
        GetSpecification getSpecification,
        GetComponentPlaceholderValues getValues)
    {
        var key = ComponentKey.Create(moduleId, layerId, componentTypeId, componentId);
        var module = modules.LoadModule(moduleId);
        var componentType = module.GetComponentTypeKey(layerId, componentTypeId);
        var specification = SpecificationAssetReader.Read(getSpecification, key.ToStorageKey(componentType));

        return new(
            specification?.Content,
            specification?.Sha256,
            getValues.Execute(new GetComponentPlaceholderValuesRequest(key)));
    }
}
