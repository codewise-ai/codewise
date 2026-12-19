namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitecturePlaceholderField(
    string key,
    string id,
    string? name,
    string valueType,
    bool required,
    bool many)
    : ArchitectureModelItem(key, id, name, "PlaceholderField")
{
    public string ValueType { get; } = valueType;
    public bool Required { get; } = required;
    public bool Many { get; } = many;
    public IReadOnlyList<ArchitecturePlaceholderField> Fields { get; internal set; } = [];
}
