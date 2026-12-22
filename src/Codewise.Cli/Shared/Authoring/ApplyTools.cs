using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Shared.Authoring;

/// <summary>
/// The two declarative authoring tools. They keep the agent tool surface small: one document
/// per product stage instead of one tool per REST route.
/// </summary>
[McpServerToolType]
public sealed class ApplyTools
{
    [McpServerTool, Description(
        "Creates or updates a whole architecture in one call: layers, component types with path and content templates, "
        + "placeholders, capability types (with cardinality) and slots (which may force placeholder values). "
        + "Items are upserted by id; nothing is deleted. Apply layers and "
        + "component types before capability types. Set dryRun to true to validate the document and preview the planned "
        + "actions without writing. Component types that require a template must provide contentTemplate or inherit one.")]
    public static ApplyResult ApplyArchitecture(
        [Description(
            "The architecture document. architectureId and name are required; layers, componentTypes and "
            + "capabilityTypes are optional lists that are upserted by id.")]
        ApplyArchitectureRequest request,
        ApplyArchitectureService service) =>
        service.Execute(request);

    [McpServerTool, Description(
        "Creates or updates the system design in one call: boundaries, modules, components and capabilities. Items are "
        + "upserted by id; nothing is deleted. Apply the architecture first, because modules and components reference "
        + "its layers and component types. Every component source file must already exist. Set dryRun to true to validate "
        + "the document and preview the planned actions without writing.")]
    public static ApplyResult ApplySystemDesign(
        [Description(
            "The system-design document. boundaries, modules (each with optional rootPath, default \".\"), "
            + "components and capabilities are optional lists that are upserted by id in dependency order.")]
        ApplySystemDesignRequest request,
        ApplySystemDesignService service) =>
        service.Execute(request);
}
