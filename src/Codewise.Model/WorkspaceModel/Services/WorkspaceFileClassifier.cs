using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>
/// One atomic conformance decision: given the facts about a workspace file, decide its status.
/// Building file sets, patterns, and reports is application composition.
/// </summary>
public static class WorkspaceFileClassifier
{
    public static WorkspaceFileStatus? Classify(
        bool isIgnored,
        bool isRegistered,
        bool isExpected,
        SourceFileSyncStatus sync)
    {
        if (isRegistered)
        {
            return sync switch
            {
                SourceFileSyncStatus.InSync => WorkspaceFileStatus.Controlled,
                SourceFileSyncStatus.Changed => WorkspaceFileStatus.Drifted,
                _ => WorkspaceFileStatus.Unverified
            };
        }

        if (isIgnored)
        {
            return null;
        }

        return isExpected ? WorkspaceFileStatus.Unregistered : null;
    }
}
