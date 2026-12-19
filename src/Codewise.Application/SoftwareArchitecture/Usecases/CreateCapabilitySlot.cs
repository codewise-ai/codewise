using Codewise.Application.Shared.Ports;

namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record CreateCapabilitySlotRequest(
    string ArchitectureId,
    string CapabilityTypeId,
    string SlotId,
    bool Optional,
    string? ComponentTypeKey,
    IReadOnlyDictionary<string, string>? PlaceholderValues = null);

/// <summary>
/// Declares a slot on a capability type. The required component type must already exist in
/// the same architecture, so a capability can bind a component to the slot later.
/// </summary>
public sealed class CreateCapabilitySlot(
    IArchitectureRepository architectures,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder,
    IPlaceholderValueStore store)
{
    public CapabilitySlotDetails Execute(CreateCapabilitySlotRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        CapabilitySlotComponentType.EnsureExists(architecture, request.ComponentTypeKey);
        var capabilityType = architecture.FindCapabilityType(request.CapabilityTypeId);
        if (capabilityType.Slots.Any(item => item.Id == request.SlotId))
        {
            throw new InvalidOperationException(
                $"Slot '{request.SlotId}' already exists in capability type '{capabilityType.Id}'.");
        }

        var resolution = CapabilitySlotPlaceholderValues.ResolveAndSave(
            architecture,
            capabilityType.Id,
            request.SlotId,
            request.ComponentTypeKey,
            request.PlaceholderValues,
            format,
            binder,
            store);
        try
        {
            var slot = capabilityType.CreateSlot(
                request.SlotId,
                request.Optional,
                request.ComponentTypeKey,
                resolution.Values);
            architectures.Save(architecture);

            return new CapabilitySlotDetails(
                architecture.Id,
                capabilityType.Id,
                slot.Id,
                slot.Optional,
                slot.ComponentTypeId,
                resolution.Contents);
        }
        catch
        {
            CapabilitySlotPlaceholderValues.Delete(
                store, architecture.Id, capabilityType.Id, request.SlotId, resolution.Values);
            throw;
        }
    }
}

internal static class CapabilitySlotComponentType
{
    public static void EnsureExists(Architecture architecture, string? componentTypeKey)
    {
        if (string.IsNullOrWhiteSpace(componentTypeKey))
        {
            return;
        }

        var key = ComponentTypeKey.Parse(componentTypeKey, nameof(componentTypeKey));
        if (!string.Equals(key.ArchitectureId, architecture.Id, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Component type '{componentTypeKey}' is outside architecture '{architecture.Id}'.");
        }

        _ = architecture.FindComponentType(key.LayerId, key.ComponentTypeId);
    }
}
