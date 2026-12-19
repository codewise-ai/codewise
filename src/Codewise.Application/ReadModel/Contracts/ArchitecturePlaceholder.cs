namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitecturePlaceholder(
    string key,
    string id,
    string name,
    string valueType,
    bool many)
    : ArchitectureModelItem(key, id, name, "Placeholder")
{
    public string ValueType { get; } = valueType;
    public bool Many { get; } = many;
    public IReadOnlyList<ArchitecturePlaceholderField> Fields { get; internal set; } = [];
}
