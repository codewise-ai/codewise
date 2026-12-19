using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Codewise.Cli.SystemDesign.Mcp;

[McpServerToolType]
public sealed class BoundaryBindingTools
{
    [McpServerTool, Description("Binds a workspace boundary into a module under a module-local id and name. A module can bind each workspace boundary once.")]
    public static BoundaryBindingDetails BindBoundary(
        [Description("Module identifier.")] string moduleId,
        [Description("Module-local binding identifier.")] string bindingId,
        [Description("Module-local display name.")] string name,
        [Description("Workspace boundary identifier from the boundary catalog.")] string targetBoundaryId,
        BindBoundary handler) =>
        handler.Execute(new(moduleId, bindingId, name, targetBoundaryId));

    [McpServerTool, Description("Renames a module boundary binding id and name, and retargets it. Components that used the old id follow the new one. The implicit shared and composition bindings keep their target but may be renamed.")]
    public static BoundaryBindingDetails UpdateBoundaryBinding(
        [Description("Module identifier.")] string moduleId,
        [Description("Current module-local binding identifier.")] string bindingId,
        [Description("Module-local display name.")] string name,
        [Description("Workspace boundary identifier from the boundary catalog.")] string targetBoundaryId,
        UpdateBoundaryBinding handler,
        [Description("New module-local binding identifier; omit to keep it.")] string? newBindingId = null) =>
        handler.Execute(new(
            moduleId,
            bindingId,
            newBindingId ?? bindingId,
            name,
            targetBoundaryId));

    [McpServerTool, Description("Removes a module boundary binding that no component uses. The shared and composition bindings are reserved and cannot be removed.")]
    public static string UnbindBoundary(
        [Description("Module identifier.")] string moduleId,
        [Description("Module-local binding identifier.")] string bindingId,
        UnbindBoundary handler)
    {
        handler.Execute(new(moduleId, bindingId));
        return $"Unbound boundary binding '{bindingId}' from module '{moduleId}'.";
    }
}
