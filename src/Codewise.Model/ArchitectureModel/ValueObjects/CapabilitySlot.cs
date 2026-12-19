using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

public sealed record CapabilitySlot
{
    public CapabilitySlot(
        string id,
        bool optional,
        string? componentTypeId,
        IReadOnlyList<CapabilitySlotPlaceholderValue>? placeholderValues = null)
    {
        Id = IdentifierSegment.Create(id, nameof(id)).Value;
        Optional = optional;
        ComponentTypeId = componentTypeId;
        PlaceholderValues = placeholderValues ?? [];
        if (PlaceholderValues.Select(value => value.Id).Distinct(StringComparer.Ordinal).Count()
            != PlaceholderValues.Count)
        {
            throw new InvalidOperationException(
                $"Slot '{Id}' declares the same placeholder value more than once.");
        }
    }

    public string Id { get; }
    public bool Optional { get; }
    public string? ComponentTypeId { get; }
    public IReadOnlyList<CapabilitySlotPlaceholderValue> PlaceholderValues { get; }
}
