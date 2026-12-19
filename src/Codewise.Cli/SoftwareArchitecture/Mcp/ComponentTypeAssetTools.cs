using System.ComponentModel;
using Codewise.Cli.Shared.Mcp;
using ModelContextProtocol.Server;

namespace Codewise.Cli.SoftwareArchitecture.Mcp;

/// <summary>
/// The aggregated asset package of one component type, assembled by the delivery: specification,
/// effective templates, and the per-placeholder specifications.
/// </summary>
public sealed record ComponentTypeAsset(
    string? Specification,
    string? SpecificationSha256,
    string? ContentTemplate,
    string? ContentTemplateSha256,
    string? PathTemplate,
    string? PathTemplateSha256,
    string? Sample,
    string? SampleSha256,
    IReadOnlyList<PlaceholderSpecificationEntry> Placeholders);

public sealed record PlaceholderSpecificationEntry(string Id, string Name, string? Specification);

/// <summary>
/// Read-only MCP access to a component type's asset package. Specifications are optional
/// Markdown; write them through <c>write_specification</c> and read the complete package in
/// one call instead of navigating raw keys.
/// </summary>
[McpServerToolType]
public sealed class ComponentTypeAssetTools
{
    [McpServerTool, Description(
        "Reads a component type's asset package in one call: its Markdown specification, the effective Scriban content and path "
        + "templates (the inherited one when the type declares none), the optional local sample guide, and the Markdown "
        + "specification of every placeholder declared by the type (inherited placeholders are not included). "
        + "The sample is plain text, never inherited, and never used for rendering. Absent assets are null.")]
    public static ComponentTypeAsset ReadComponentTypeAssets(
        [Description("Architecture identifier.")] string architectureId,
        [Description("Layer identifier.")] string layerId,
        [Description("Component type identifier.")] string componentTypeId,
        GetComponentType getType,
        GetSpecification getSpecification,
        GetComponentTypeContentTemplate getContentTemplate,
        GetComponentTypePathTemplate getPathTemplate,
        GetComponentTypeSample getSample)
    {
        var key = ComponentTypeKey.Create(architectureId, layerId, componentTypeId);
        var details = getType.Execute(new GetComponentTypeRequest(architectureId, layerId, componentTypeId));
        var specification = SpecificationAssetReader.Read(getSpecification, key.ToStorageKey());
        var contentTemplate = getContentTemplate.Execute(new GetComponentTypeContentTemplateRequest(key));
        var pathTemplate = getPathTemplate.Execute(new GetComponentTypePathTemplateRequest(key));
        var sample = getSample.Execute(new GetComponentTypeSampleRequest(key));

        return new(
            specification?.Content,
            specification?.Sha256,
            contentTemplate?.Content,
            contentTemplate?.Sha256,
            pathTemplate?.Content,
            pathTemplate?.Sha256,
            sample?.Content,
            sample?.Sha256,
            details.Placeholders.Select(placeholder => new PlaceholderSpecificationEntry(
                placeholder.Id,
                placeholder.Name,
                SpecificationAssetReader.Read(
                    getSpecification,
                    PlaceholderKey.Create(key, placeholder.Id).ToStorageKey())?.Content))
                .ToArray());
    }
}
