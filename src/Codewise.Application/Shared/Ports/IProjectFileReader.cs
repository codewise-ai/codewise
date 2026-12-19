namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Reads source files owned by the project. Kept separate from specification storage so
/// specification assets can move to a database without affecting project sources.
/// </summary>
public interface IProjectFileReader
{
    bool Exists(string relativePath);
    ProjectFileContent? Read(string relativePath);
}
