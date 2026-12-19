namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record DeleteCapabilitySlotRequest(
    string ArchitectureId,
    string CapabilityTypeId,
    string SlotId);

/// <summary>Removes an empty slot from a capability type.</summary>
public sealed class DeleteCapabilitySlot(
    IArchitectureRepository architectures,
    IPlaceholderValueStore store)
{
    public void Execute(DeleteCapabilitySlotRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        var capabilityType = architecture.FindCapabilityType(request.CapabilityTypeId);
        var slot = capabilityType.FindSlot(request.SlotId);
        capabilityType.RemoveSlot(request.SlotId);
        architectures.Save(architecture);
        CapabilitySlotPlaceholderValues.Delete(
            store,
            architecture.Id,
            capabilityType.Id,
            slot.Id,
            slot.PlaceholderValues);
    }
}
