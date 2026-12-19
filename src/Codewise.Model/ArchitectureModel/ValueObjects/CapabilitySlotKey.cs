using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a slot inside a capability type.</summary>
public sealed record CapabilitySlotKey
{
    private CapabilitySlotKey(CapabilityTypeKey capabilityType, string slotId)
    {
        CapabilityType = capabilityType;
        SlotId = IdentifierSegment.Create(slotId, nameof(slotId)).Value;
    }

    public CapabilityTypeKey CapabilityType { get; }
    public string SlotId { get; }

    public static CapabilitySlotKey Create(CapabilityTypeKey capabilityType, string slotId) =>
        new(capabilityType, slotId);

    public string ToStorageKey() =>
        $"{CapabilityType.ToStorageKey()}/@SLOTS/{SlotId}";
}
