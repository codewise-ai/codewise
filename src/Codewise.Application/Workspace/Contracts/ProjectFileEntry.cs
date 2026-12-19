namespace Codewise.Application.Workspace.Contracts;

/// <summary>One project file discovered by the workspace inventory.</summary>
public sealed record ProjectFileEntry(string RelativePath, long Size);
