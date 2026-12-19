
namespace Codewise.Application.Development.Usecases;

public sealed record CheckComponentSourceSyncRequest(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId);

public sealed record ComponentSourceSyncStatus(
    string ComponentId,
    string SourcePath,
    string? ExpectedSha256,
    string? ActualSha256,
    string Status);

/// <summary>Compares the registered source hash with the current file.</summary>
public sealed class CheckComponentSourceSync(
    IModuleRepository modules,
    IProjectSourceFileReader projectFiles)
{
    public ComponentSourceSyncStatus Execute(CheckComponentSourceSyncRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var module = modules.LoadModule(request.ModuleId);
        var component = module.FindComponent(
            request.LayerId, request.ComponentTypeId, request.ComponentId);
        var sourceFile = component.SourceFile
            ?? throw new InvalidOperationException(
                $"Component '{request.ComponentId}' has no source file.");
        var actualHash = projectFiles.Exists(sourceFile.RelativePath)
            ? projectFiles.ComputeSha256(sourceFile.RelativePath)
            : null;
        return new ComponentSourceSyncStatus(
            request.ComponentId,
            sourceFile.RelativePath,
            sourceFile.Sha256,
            actualHash,
            GetSyncStatus(sourceFile.Sha256, actualHash));
    }

    private static string GetSyncStatus(string? expectedSha256, string? actualSha256) =>
        SourceFileSynchronization.Compare(expectedSha256, actualSha256) switch
        {
            SourceFileSyncStatus.Missing => "missing",
            SourceFileSyncStatus.Untracked => "untracked",
            SourceFileSyncStatus.InSync => "inSync",
            SourceFileSyncStatus.Changed => "changed",
            _ => throw new ArgumentOutOfRangeException(nameof(actualSha256))
        };
}
