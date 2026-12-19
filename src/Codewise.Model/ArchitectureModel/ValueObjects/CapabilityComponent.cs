using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// One component contribution of a capability: the slot it fills, the component that fills
/// it, and the layer and module-local boundary binding of that component.
/// </summary>
public sealed record CapabilityComponent
{
    public CapabilityComponent(
        string slotId,
        string componentId,
        string layerId,
        string boundaryId)
    {
        SlotId = IdentifierSegment.Create(slotId, nameof(slotId)).Value;
        ComponentId = IdentifierSegment.Create(componentId, nameof(componentId)).Value;
        LayerId = IdentifierSegment.Create(layerId, nameof(layerId)).Value;
        BoundaryId = IdentifierSegment.Create(boundaryId, nameof(boundaryId)).Value;
    }

    public string SlotId { get; }
    public string ComponentId { get; }
    public string LayerId { get; }
    public string BoundaryId { get; }
}
