using Codewise.Model.ArchitectureModel;

namespace Codewise.Application.Development.Usecases;

public sealed record CapabilityComponentInput(
    string SlotId,
    string ComponentId,
    string LayerId,
    string BoundaryId);

public sealed record SetCapabilityRequest(
    string ModuleId,
    string CapabilityTypeId,
    string CapabilityId,
    string Name,
    IReadOnlyList<CapabilityComponentInput> Components);

public sealed record SetCapabilityResult(bool Created, string Kind, string Id);

/// <summary>Creates or updates a capability inside a capability type.</summary>
public sealed class SetCapability(IModuleRepository modules)
{
    public SetCapabilityResult Execute(SetCapabilityRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var module = modules.LoadModule(request.ModuleId);
        var components = (request.Components ?? [])
            .Select(component => new CapabilityComponent(
                component.SlotId,
                component.ComponentId,
                component.LayerId,
                component.BoundaryId))
            .ToArray();
        var created = module.WriteCapability(
            request.CapabilityTypeId,
            request.CapabilityId,
            request.Name,
            components);
        modules.Save(module);
        return new SetCapabilityResult(created, "Capability", request.CapabilityId);
    }
}
