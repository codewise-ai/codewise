namespace Codewise.Application.Shared.Ports;

public interface IProjectSourceFileReader
{
    bool PathComparisonIsCaseSensitive { get; }
    bool Exists(string projectRelativePath);
    string GetCanonicalRelativePath(string projectRelativePath);
    ProjectSourceFile Read(string projectRelativePath);
    string ComputeSha256(string projectRelativePath);
}
