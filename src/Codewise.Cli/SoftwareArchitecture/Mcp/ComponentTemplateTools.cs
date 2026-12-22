using System.ComponentModel;
using Codewise.Application;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Codewise.Cli.SoftwareArchitecture.Mcp;

[McpServerToolType]
public sealed class ComponentTemplateTools
{
    [McpServerTool, Description(
        "Creates a component type with a path template and a Scriban content template initialized immediately. "
        + "A placeholder declares its value shape with valueType (text, number, boolean, or record) and, for records, "
        + "a nested fields list; set many to declare an array. Set requiresTemplate to true when the agent must write "
        + "exactly the rendered content; the default is false, which lets the agent author the source file freely. "
        + "cardinality limits how many components the type may have: many (default), one-per-boundary, one-per-layer, or one-per-module. "
        + "An optional base type key is architectureId/layerId/componentTypeId.")]
    public static ComponentTypeCreationResult CreateComponentType(
        string architectureId,
        string layerId,
        string componentTypeId,
        string name,
        string kind,
        CreateComponentType service,
        string? filePathTemplate = null,
        string? contentTemplate = null,
        string? baseComponentTypeKey = null,
        IReadOnlyList<DeclaredPlaceholder>? placeholders = null,
        bool requiresTemplate = false,
        string? cardinality = null) => service.Execute(
            new CreateComponentTypeRequest(
                architectureId, layerId, componentTypeId, name, kind, filePathTemplate, contentTemplate,
                baseComponentTypeKey, placeholders, requiresTemplate, cardinality));

    [McpServerTool, Description("Reads a component type's declared metadata, declared and effective placeholder shapes (valueType, many, nested fields), base type, and effective templates.")]
    public static ComponentTypeDetails GetComponentType(
        string architectureId, string layerId, string componentTypeId, GetComponentType service) =>
        service.Execute(new GetComponentTypeRequest(architectureId, layerId, componentTypeId));

    [McpServerTool, Description("Updates a component type's name, kind, base type, requiresTemplate, cardinality, and declared placeholders including their value shapes. requiresTemplate defaults to the current value when omitted; true requires the agent to write exactly the rendered content, false allows free-form source. cardinality is many, one-per-boundary, one-per-layer, or one-per-module and defaults to the current value when omitted. The path template has its own asset command. Replacing a placeholder replaces its whole shape. An optional base type key is architectureId/layerId/componentTypeId.")]
    public static ComponentTypeDetails UpdateComponentType(
        string architectureId,
        string layerId,
        string componentTypeId,
        string name,
        string kind,
        UpdateComponentType service,
        string? baseComponentTypeKey = null,
        IReadOnlyList<DeclaredPlaceholder>? placeholders = null,
        bool? requiresTemplate = null,
        string? cardinality = null) => service.Execute(
            new UpdateComponentTypeRequest(
                architectureId, layerId, componentTypeId, name, kind, baseComponentTypeKey, placeholders,
                requiresTemplate, cardinality));

    [McpServerTool, Description("Returns component-type metadata, effective placeholder shapes, effective path and content templates, isIncomplete, and requiresTemplate. contentTemplate is the effective template (local or inherited); its content is empty when the type has no template content yet. requiresTemplate is true when the agent must write source content that exactly matches the rendered template; false allows free-form source.")]
    public static ComponentTypeContext ReadComponentTypeContext(
        string architectureId, string layerId, string componentTypeId, GetComponentTypeContext context) =>
        context.Execute(new GetComponentTypeContextRequest(architectureId, layerId, componentTypeId));

    [McpServerTool, Description("Previews a component file path and content by rendering the effective Scriban templates without writing the file. Values are YAML and must match each placeholder's declared shape; an invalid value is reported with the expected shape. Use a literal block scalar (| or |-) for multiline text. Set allowExistingFile for an existing component update; invalid and unsafe paths are always rejected.")]
    public static TemplateRenderResult PreviewComponent(
        [Description("Architecture identifier.")] string architectureId,
        [Description("Layer identifier.")] string layerId,
        [Description("Component type identifier.")] string componentTypeId,
        [Description("Proposed component ID.")] string componentId,
        [Description("Proposed component name.")] string componentName,
        [Description("Values keyed by the exact declared placeholder IDs. Values are YAML; use a literal block scalar (| or |-) for multiline text and a YAML sequence when the placeholder is many.")] IReadOnlyDictionary<string, string> placeholderValues,
        PreviewComponent service,
        [Description("Set true when previewing an update to an existing component file.")] bool allowExistingFile = false,
        [Description("Module-local boundary binding identifier used by path templates that group use cases by boundary.")] string? boundaryBindingId = null) =>
        service.Execute(new PreviewComponentRequest(
            architectureId, layerId, componentTypeId, componentId, componentName,
            placeholderValues, allowExistingFile, boundaryBindingId));

    [McpServerTool, Description("Reads a component-type Scriban content template and its SHA-256 hash. The effective inherited template is returned when the type has no local template.")]
    public static ComponentTypeContentTemplateContent ReadComponentTypeContentTemplate(
        string architectureId, string layerId, string componentTypeId,
        GetComponentTypeContentTemplate query) =>
        query.Execute(new GetComponentTypeContentTemplateRequest(
            ComponentTypeKey.Create(architectureId, layerId, componentTypeId)))
        ?? throw new McpException($"No content template exists for component type '{componentTypeId}'.");

    [McpServerTool, Description("Reads a component type's optional local sample guide (sample.txt) and its SHA-256 hash. Samples are plain text, never inherited, and never used for rendering.")]
    public static ComponentTypeSampleContent ReadComponentTypeSample(
        string architectureId, string layerId, string componentTypeId,
        GetComponentTypeSample query) =>
        query.Execute(new GetComponentTypeSampleRequest(
            ComponentTypeKey.Create(architectureId, layerId, componentTypeId)))
        ?? throw new McpException($"No sample exists for component type '{componentTypeId}'.");

    [McpServerTool, Description("Writes a component-type Scriban content template. Omit expectedSha256 to create it; pass the hash returned by the get tool to update it.")]
    public static string SetComponentTypeContentTemplate(
        string architectureId, string layerId, string componentTypeId, string content,
        SetComponentTypeContentTemplate handler,
        string? expectedSha256 = null) =>
        handler.Execute(new SetComponentTypeContentTemplateRequest(
            ComponentTypeKey.Create(architectureId, layerId, componentTypeId),
            new SpecificationUpdate(content, expectedSha256)));

    [McpServerTool, Description("Reads the effective component-type path template and its SHA-256 hash.")]
    public static ComponentTypePathTemplateContent ReadComponentTypePathTemplate(
        string architectureId, string layerId, string componentTypeId,
        GetComponentTypePathTemplate query) =>
        query.Execute(new GetComponentTypePathTemplateRequest(
            ComponentTypeKey.Create(architectureId, layerId, componentTypeId)))
        ?? throw new McpException($"No path template is defined for component type '{componentTypeId}'.");

    [McpServerTool, Description("Writes the component-type path template. Omit expectedSha256 to set it; pass the hash returned by the get tool to update it.")]
    public static string SetComponentTypePathTemplate(
        string architectureId, string layerId, string componentTypeId, string content,
        SetComponentTypePathTemplate handler,
        string? expectedSha256 = null) =>
        handler.Execute(new SetComponentTypePathTemplateRequest(
            ComponentTypeKey.Create(architectureId, layerId, componentTypeId),
            new SpecificationUpdate(content, expectedSha256)));
}
