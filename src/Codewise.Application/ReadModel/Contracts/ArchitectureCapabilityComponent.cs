namespace Codewise.Application.ReadModel.Contracts;

/// <summary>One component contribution of a capability, resolved for read models.</summary>
public sealed class ArchitectureCapabilityComponent(
    string key,
    string slotId,
    string componentId,
    string layerId,
    string boundaryId,
    string name)
    : ArchitectureModelItem(key, slotId, name, "CapabilityComponent")
{
    public string SlotId { get; } = slotId;
    public string ComponentId { get; } = componentId;
    public string LayerId { get; } = layerId;
    public string BoundaryId { get; } = boundaryId;
    public ArchitectureComponent? Component { get; internal set; }
    public ArchitectureCapabilitySlot? Slot { get; internal set; }
    public ArchitectureLayer? Layer { get; internal set; }
    public ArchitectureBoundaryBinding? BoundaryBinding { get; internal set; }
    public ArchitectureBoundary? Boundary { get; internal set; }
}
