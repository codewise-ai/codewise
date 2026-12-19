namespace Codewise.Application.SoftwareArchitecture.Contracts;

/// <summary>Read model of one capability type slot.</summary>
public sealed record CapabilitySlotDetails(
    string ArchitectureId,
    string CapabilityTypeId,
    string SlotId,
    bool Optional,
    string? ComponentTypeKey,
    IReadOnlyDictionary<string, string> PlaceholderValues);
