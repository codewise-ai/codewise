using Codewise.Application.Shared.Ports;

namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record UpdateCapabilitySlotRequest(
    string ArchitectureId,
    string CapabilityTypeId,
    string SlotId,
    bool Optional,
    string? ComponentTypeKey,
    IReadOnlyDictionary<string, string>? PlaceholderValues = null);

/// <summary>Updates a slot's optional flag, required component type and forced placeholder values.</summary>
public sealed class UpdateCapabilitySlot(
    IArchitectureRepository architectures,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder,
    IPlaceholderValueStore store)
{
    public CapabilitySlotDetails Execute(UpdateCapabilitySlotRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        CapabilitySlotComponentType.EnsureExists(architecture, request.ComponentTypeKey);
        var capabilityType = architecture.FindCapabilityType(request.CapabilityTypeId);
        var existingSlot = capabilityType.FindSlot(request.SlotId);
        var resolution = CapabilitySlotPlaceholderValues.ResolveAndSave(
            architecture,
            capabilityType.Id,
            request.SlotId,
            request.ComponentTypeKey,
            request.PlaceholderValues,
            format,
            binder,
            store);
        var slot = capabilityType.UpdateSlot(
            request.SlotId,
            request.Optional,
            request.ComponentTypeKey,
            resolution.Values);
        architectures.Save(architecture);

        var retained = resolution.Values.Select(value => value.Id).ToHashSet(StringComparer.Ordinal);
        CapabilitySlotPlaceholderValues.Delete(
            store,
            architecture.Id,
            capabilityType.Id,
            request.SlotId,
            existingSlot.PlaceholderValues.Where(value => !retained.Contains(value.Id)));

        return new CapabilitySlotDetails(
            architecture.Id,
            capabilityType.Id,
            slot.Id,
            slot.Optional,
            slot.ComponentTypeId,
            resolution.Contents);
    }
}
