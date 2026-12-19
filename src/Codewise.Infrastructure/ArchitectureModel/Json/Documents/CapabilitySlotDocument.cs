namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class CapabilitySlotDocument
{
    public string Id { get; init; } = string.Empty;
    public bool Optional { get; init; }
    public string? ComponentTypeId { get; init; }
    public List<CapabilitySlotPlaceholderValueDocument> PlaceholderValues { get; init; } = [];

    public CapabilitySlot ToDomain() =>
        new(
            Id,
            Optional,
            string.IsNullOrWhiteSpace(ComponentTypeId) ? null : ComponentTypeId,
            PlaceholderValues.Select(value => value.ToDomain()).ToArray());

    public static CapabilitySlotDocument FromDomain(CapabilitySlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return new CapabilitySlotDocument
        {
            Id = slot.Id,
            Optional = slot.Optional,
            ComponentTypeId = slot.ComponentTypeId,
            PlaceholderValues = slot.PlaceholderValues
                .Select(CapabilitySlotPlaceholderValueDocument.FromDomain)
                .ToList()
        };
    }
}
