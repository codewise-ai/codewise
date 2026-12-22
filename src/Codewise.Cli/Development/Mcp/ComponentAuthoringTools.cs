using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Development.Mcp;

[McpServerToolType]
public sealed class ComponentAuthoringTools
{
    [McpServerTool, Description(
        "Reads every saved placeholder value of an existing component: each item has placeholderId, "
        + "content (canonical YAML), and sha256 for updates. Values are verified against their stored hashes. "
        + "Returns an empty list when the component has no stored values yet.")]
    public static IReadOnlyList<PlaceholderValueContent> ReadComponentPlaceholderValues(
        string moduleId, string layerId, string componentTypeId, string componentId,
        GetComponentPlaceholderValues values,
        GetPlaceholderValue value)
    {
        var componentKey = ComponentKey.Create(moduleId, layerId, componentTypeId, componentId);
        return values.Execute(new GetComponentPlaceholderValuesRequest(componentKey))
            .Keys
            .OrderBy(placeholderId => placeholderId, StringComparer.Ordinal)
            .Select(placeholderId => value.Execute(new GetPlaceholderValueRequest(
                PlaceholderValueKey.Create(componentKey, placeholderId)))
                ?? throw new McpException(
                    $"No value is stored for placeholder '{placeholderId}'."))
            .ToArray();
    }

    [McpServerTool, Description(
        "Reads one saved placeholder value for a component: placeholderId, content (canonical YAML), and sha256. "
        + "Fails with a tool error when no value has been written for the placeholder.")]
    public static PlaceholderValueContent ReadPlaceholderValue(
        string moduleId, string layerId, string componentTypeId, string componentId,
        string placeholderId, GetPlaceholderValue query)
    {
        var result = query.Execute(new GetPlaceholderValueRequest(PlaceholderValueKey.Create(
            ComponentKey.Create(moduleId, layerId, componentTypeId, componentId), placeholderId)));
        return result?.Content is not null
            ? result
            : throw new McpException($"No value is stored for placeholder '{placeholderId}'.");
    }

    [McpServerTool, Description("Writes one placeholder value for a component. Omit expectedSha256 to create it; pass the hash returned by the get tool to update it.")]
    public static PlaceholderValueContent SetPlaceholderValue(
        string moduleId, string layerId, string componentTypeId, string componentId,
        string placeholderId, string content, SetPlaceholderValue handler,
        string? expectedSha256 = null) =>
        handler.Execute(new SetPlaceholderValueRequest(
            PlaceholderValueKey.Create(
                ComponentKey.Create(moduleId, layerId, componentTypeId, componentId), placeholderId),
            new SpecificationUpdate(content, expectedSha256)));

    [McpServerTool, Description("Compares the registered source hash with the current file. Reports missing, untracked, changed, or inSync without modifying the model.")]
    public static ComponentSourceSyncStatus CheckComponentSourceSync(
        string moduleId, string layerId, string componentTypeId, string componentId,
        CheckComponentSourceSync query) =>
        query.Execute(new CheckComponentSourceSyncRequest(
            moduleId, layerId, componentTypeId, componentId));

    [McpServerTool, Description(
        "Creates or updates a component. A component that does not exist in the component type is created, an existing one is updated; "
        + "there is no separate create and update tool. Placeholder values are persisted as component-owned .yaml assets; a structured value is YAML that must match the declared shape, and multiline text can use a literal block scalar. The source file must already exist at sourcePath and its path must match the effective path template. When the component type has requiresTemplate set to true, the content must also exactly match the effective content template rendered from those values; otherwise the content is free-form. "
        + "Specifications are optional "
        + "Markdown sidecars addressed by the component's model-relative URI. Persists the model atomically and reports whether the component was created.")]
    public static SetComponentResult WriteComponent(
        [Description("Module identifier.")] string moduleId,
        [Description("Layer identifier.")] string layerId,
        [Description("Component type identifier.")] string componentTypeId,
        [Description("Component identifier, unique within the module.")] string componentId,
        [Description("Component display name.")] string name,
        [Description("Module-local boundary binding identifier. Each module always binds the shared and composition boundaries.")] string boundaryBindingId,
        [Description("Project-relative path to the already-existing source file.")] string sourcePath,
        [Description("Component template placeholder values keyed by placeholder ID. Values are YAML; use a literal block scalar (| or |-) for multiline text and a YAML sequence when the placeholder is many.")] IReadOnlyDictionary<string, string> placeholderValues,
        SetComponent handler) => handler.Execute(new SetComponentRequest(
            moduleId, layerId, componentTypeId, componentId, name, boundaryBindingId, sourcePath, placeholderValues));
}
