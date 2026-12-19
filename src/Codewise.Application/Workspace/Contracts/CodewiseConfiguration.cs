namespace Codewise.Application.Workspace.Contracts;

/// <summary>The persisted workspace configuration: the localhost port and data directory name.</summary>
public sealed record CodewiseConfiguration(int Port, string CodewiseDirectory)
{
    public const int DefaultPort = 43127;
    public const string DefaultCodewiseDirectory = ".codewise";
}
