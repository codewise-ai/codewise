using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Describes how a source file compares with the hash recorded in the architecture.</summary>
public enum SourceFileSyncStatus
{
    Missing,
    Untracked,
    InSync,
    Changed
}
