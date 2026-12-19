namespace Codewise.Application.Development.Usecases;

public sealed record GetComponentRequest(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId);

public sealed class GetComponent(IModuleRepository modules)
{
    public ComponentDetails Execute(GetComponentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var module = modules.LoadModule(request.ModuleId);
        var component = FindComponent(module, request);
        return ComponentDetailsMapper.ToDetails(
            module,
            request.LayerId,
            request.ComponentTypeId,
            component,
            module.FindBoundaryBinding(component.BoundaryBindingId));
    }

    private static Component FindComponent(Module module, GetComponentRequest request) =>
        module.FindComponentType(request.LayerId, request.ComponentTypeId)
            .FindComponent(request.ComponentId);
}
