namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureCapabilitySlot(string key, string id, bool optional)
    : ArchitectureModelItem(key, id, null, "CapabilitySlot")
{
    public bool Optional { get; } = optional;
    public ArchitectureComponentType? ComponentType { get; internal set; }
    public IReadOnlyList<ArchitectureCapabilitySlotPlaceholderValue> PlaceholderValues { get; internal set; } = [];
}
