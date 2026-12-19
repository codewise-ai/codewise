namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureSourceFile(string key, string path, string? sha256)
    : ArchitectureModelItem(key, null, null, "SourceFile")
{
    public string Path { get; } = path;
    public string? Sha256 { get; } = sha256;
}
