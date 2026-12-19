namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureLayer(string key, string id, string name, string kind)
    : ArchitectureModelItem(key, id, name, "Layer")
{
    public string Kind { get; } = kind;
    public IReadOnlyList<ArchitectureLayer> Dependencies { get; internal set; } = [];
    public IReadOnlyList<ArchitectureComponentType> ComponentTypes { get; internal set; } = [];
}
