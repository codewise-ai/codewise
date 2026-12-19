namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureCapability(string key, string id, string name)
    : ArchitectureModelItem(key, id, name, "Capability")
{
    public IReadOnlyList<ArchitectureCapabilityComponent> Components { get; internal set; } = [];
}
