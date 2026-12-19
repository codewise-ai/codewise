namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureCapabilityType(
    string key, string id, string name, string cardinality)
    : ArchitectureModelItem(key, id, name, "CapabilityType")
{
    public string Cardinality { get; } = cardinality;
    public IReadOnlyList<ArchitectureCapabilitySlot> Slots { get; internal set; } = [];
    public IReadOnlyList<ArchitectureCapability> Capabilities { get; internal set; } = [];
}
