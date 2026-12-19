namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>
/// A capability instance belongs to a module and points at a capability type in the
/// module's architecture. A capability is a cluster: it references one component per slot.
/// </summary>
public sealed class ModuleCapabilityDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string CapabilityTypeId { get; init; } = string.Empty;
    public List<CapabilityComponentDocument> Components { get; init; } = [];

    /// <summary>Legacy single-component shape; read only for migration.</summary>
    public string? ComponentId { get; init; }
    public string? SlotId { get; init; }

    public Capability ToDomain(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (Components.Count > 0)
        {
            return new Capability(
                Id,
                Name,
                Components.Select(component => component.ToDomain()).ToArray());
        }

        if (string.IsNullOrWhiteSpace(SlotId) || string.IsNullOrWhiteSpace(ComponentId))
        {
            throw new InvalidOperationException(
                $"Capability '{Id}' does not declare any components.");
        }

        var capabilityType = module.FindCapabilityType(CapabilityTypeId);
        var slot = capabilityType.FindSlot(SlotId);
        if (slot.ComponentTypeId is null)
        {
            throw new InvalidOperationException(
                $"Slot '{SlotId}' in capability type '{CapabilityTypeId}' "
                + "does not declare the component type it requires.");
        }

        var typeKey = ComponentTypeKey.Parse(slot.ComponentTypeId, nameof(SlotId));
        var component = module.FindComponent(
            typeKey.LayerId, typeKey.ComponentTypeId, ComponentId);
        return new Capability(
            Id,
            Name,
            [
                new CapabilityComponent(
                    SlotId,
                    ComponentId,
                    typeKey.LayerId,
                    component.BoundaryBindingId)
            ]);
    }

    public static ModuleCapabilityDocument FromDomain(
        string capabilityTypeId,
        Capability capability)
    {
        ArgumentNullException.ThrowIfNull(capability);
        return new ModuleCapabilityDocument
        {
            Id = capability.Id,
            Name = capability.Name,
            CapabilityTypeId = capabilityTypeId,
            Components = capability.Components
                .Select(CapabilityComponentDocument.FromDomain)
                .ToList()
        };
    }
}
