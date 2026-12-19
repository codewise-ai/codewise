using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a capability inside a capability type.</summary>
public sealed record CapabilityKey
{
    private CapabilityKey(CapabilityTypeKey capabilityType, string capabilityId)
    {
        CapabilityType = capabilityType;
        CapabilityId = IdentifierSegment.Create(capabilityId, nameof(capabilityId)).Value;
    }

    public CapabilityTypeKey CapabilityType { get; }
    public string CapabilityId { get; }

    public static CapabilityKey Create(CapabilityTypeKey capabilityType, string capabilityId) =>
        new(capabilityType, capabilityId);

    public string ToStorageKey() =>
        $"{CapabilityType.ToStorageKey()}/@CAPABILITIES/{CapabilityId}";
}
