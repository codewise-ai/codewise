namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitecturePlaceholderValue(string key, string id, string sha256)
    : ArchitectureModelItem(key, id, null, "PlaceholderValue")
{
    public string Sha256 { get; } = sha256;
}
