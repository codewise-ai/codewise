namespace Codewise.Application.ReadModel.Contracts;

public abstract class ArchitectureModelItem(
    string key,
    string? id,
    string? name,
    string metaclass)
{
    public string Key { get; } = key;
    public string? Id { get; } = id;
    public string? Name { get; } = name;
    public string Metaclass { get; } = metaclass;
}
