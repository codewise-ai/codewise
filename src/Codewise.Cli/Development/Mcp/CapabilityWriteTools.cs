using System.ComponentModel;
using Codewise.Application.Development.Usecases;
using ModelContextProtocol.Server;

namespace Codewise.Cli.Development.Mcp;

[McpServerToolType]
public sealed class CapabilityWriteTools
{
    [McpServerTool, Description(
        "Creates or updates a capability inside a capability type. A capability that does not exist in the capability type is created, "
        + "an existing one is updated; there is no separate create and update tool. Each component item fills a slot declared by the "
        + "capability type and must be of the component type that the slot requires, with its layer and boundary binding. "
        + "Persists the model atomically.")]
    public static SetCapabilityResult WriteCapability(
        [Description("Module identifier.")] string moduleId,
        [Description("Capability type identifier.")] string capabilityTypeId,
        [Description("Capability identifier, unique within the capability type.")] string capabilityId,
        [Description("Capability display name.")] string name,
        [Description("Component contributions, each with slotId, componentId, layerId and boundaryId.")]
        IReadOnlyList<CapabilityComponentInput> components,
        SetCapability handler) => handler.Execute(new SetCapabilityRequest(
            moduleId, capabilityTypeId, capabilityId, name, components));
}
