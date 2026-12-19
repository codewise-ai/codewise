namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class SourceFileDocument
{
    public string Path { get; init; } = string.Empty;
    public string? Sha256 { get; init; }

    public SourceFile ToDomain() => new(Path, Sha256);

    public static SourceFileDocument FromDomain(SourceFile sourceFile)
    {
        ArgumentNullException.ThrowIfNull(sourceFile);
        return new SourceFileDocument
        {
            Path = sourceFile.RelativePath,
            Sha256 = sourceFile.Sha256
        };
    }
}
