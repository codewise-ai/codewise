namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureModule(string key, string id, string name, string architectureId)
    : ArchitectureModelItem(key, id, name, "Module")
{
    public string ArchitectureId { get; } = architectureId;
    public IReadOnlyList<ArchitectureBoundaryBinding> Boundaries { get; internal set; } = [];
    public IReadOnlyList<ArchitectureLayer> Layers { get; internal set; } = [];
    public IReadOnlyList<ArchitectureCapabilityType> CapabilityTypes { get; internal set; } = [];
}
