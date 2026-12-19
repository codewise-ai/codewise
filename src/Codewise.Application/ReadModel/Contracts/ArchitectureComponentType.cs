namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureComponentType(
    string key,
    string id,
    string name,
    string kind,
    string? filePathTemplate,
    bool isIncomplete,
    bool requiresTemplate,
    string cardinality)
    : ArchitectureModelItem(key, id, name, "ComponentType")
{
    public string Kind { get; } = kind;
    public string? FilePathTemplate { get; } = filePathTemplate;
    public bool IsIncomplete { get; } = isIncomplete;
    public bool RequiresTemplate { get; } = requiresTemplate;
    public string Cardinality { get; } = cardinality;
    public ArchitectureComponentType? BaseComponentType { get; internal set; }
    public IReadOnlyList<ArchitecturePlaceholder> Placeholders { get; internal set; } = [];
    public IReadOnlyList<ArchitectureComponent> Components { get; internal set; } = [];
}
