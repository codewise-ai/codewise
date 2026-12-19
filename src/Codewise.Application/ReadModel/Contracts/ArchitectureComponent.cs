namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureComponent(string key, string id, string name)
    : ArchitectureModelItem(key, id, name, "Component")
{
    public ArchitectureSourceFile? SourceFile { get; internal set; }
    public ArchitectureBoundaryBinding? BoundaryBinding { get; internal set; }
    public ArchitectureBoundary? Boundary { get; internal set; }
    public IReadOnlyList<ArchitecturePlaceholderValue> PlaceholderValues { get; internal set; } = [];
}
