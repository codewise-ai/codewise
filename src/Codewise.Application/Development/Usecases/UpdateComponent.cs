namespace Codewise.Application.Development.Usecases;

public sealed record UpdateComponentRequest(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId,
    string Name,
    string BoundaryBindingId);

/// <summary>
/// Updates a registered component's name and boundary binding. The binding must exist in the
/// module; structural rules such as source-path uniqueness stay in the domain aggregate.
/// </summary>
public sealed class UpdateComponent(IModuleRepository modules)
{
    public ComponentDetails Execute(UpdateComponentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.BoundaryBindingId);

        var module = modules.LoadModule(request.ModuleId);
        var component = module.FindComponentType(request.LayerId, request.ComponentTypeId)
            .FindComponent(request.ComponentId);
        var sourceFile = component.SourceFile
            ?? throw new InvalidOperationException(
                $"Component '{request.ComponentId}' does not have a source file and cannot be updated.");
        var binding = module.FindBoundaryBinding(request.BoundaryBindingId);

        module.WriteComponent(
            request.LayerId,
            request.ComponentTypeId,
            request.ComponentId,
            request.Name,
            request.BoundaryBindingId,
            sourceFile);
        modules.Save(module);
        return ComponentDetailsMapper.ToDetails(
            module,
            request.LayerId,
            request.ComponentTypeId,
            component,
            binding);
    }
}
