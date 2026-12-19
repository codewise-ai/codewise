namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class CapabilityComponentDocument
{
    public string SlotId { get; init; } = string.Empty;
    public string ComponentId { get; init; } = string.Empty;
    public string LayerId { get; init; } = string.Empty;
    public string BoundaryId { get; init; } = string.Empty;

    public CapabilityComponent ToDomain() =>
        new(SlotId, ComponentId, LayerId, BoundaryId);

    public static CapabilityComponentDocument FromDomain(CapabilityComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return new CapabilityComponentDocument
        {
            SlotId = component.SlotId,
            ComponentId = component.ComponentId,
            LayerId = component.LayerId,
            BoundaryId = component.BoundaryId
        };
    }
}
