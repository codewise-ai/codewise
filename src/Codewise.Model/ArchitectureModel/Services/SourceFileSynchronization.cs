using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// Compares the hash recorded in the architecture with the hash of the file on disk.
/// The rule belongs to the model: a registered component is synchronized only when both
/// hashes are present and equal.
/// </summary>
public static class SourceFileSynchronization
{
    public static SourceFileSyncStatus Compare(string? expectedSha256, string? actualSha256) =>
        actualSha256 is null
            ? SourceFileSyncStatus.Missing
            : string.IsNullOrWhiteSpace(expectedSha256)
                ? SourceFileSyncStatus.Untracked
                : string.Equals(expectedSha256, actualSha256, StringComparison.OrdinalIgnoreCase)
                    ? SourceFileSyncStatus.InSync
                    : SourceFileSyncStatus.Changed;
}
