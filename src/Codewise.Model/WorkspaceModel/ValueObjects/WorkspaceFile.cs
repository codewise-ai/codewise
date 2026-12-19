using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>A project file observed in the workspace snapshot used for conformance checks.</summary>
public sealed record WorkspaceFile(string RelativePath, string? ActualSha256);
