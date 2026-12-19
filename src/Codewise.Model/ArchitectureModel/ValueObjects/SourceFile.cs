using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>A project-relative source file. Paths are normalized once, on the way in.</summary>
public sealed record SourceFile
{
    private readonly string _relativePath;

    public SourceFile(string relativePath, string? sha256)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        _relativePath = Normalize(relativePath);
        Sha256 = sha256;
    }

    public string RelativePath
    {
        get => _relativePath;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _relativePath = Normalize(value);
        }
    }
    public string? Sha256 { get; init; }

    private static string Normalize(string path) => path.Replace('\\', '/');
}
