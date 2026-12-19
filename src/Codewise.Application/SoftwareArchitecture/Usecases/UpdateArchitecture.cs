namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record UpdateArchitectureRequest(string ArchitectureId, string Name);

public sealed record ArchitectureUpdateResult(string ArchitectureId, string Name);

/// <summary>Renames an existing architecture. The id never changes, so references stay valid.</summary>
public sealed class UpdateArchitecture(IArchitectureRepository architectures)
{
    public ArchitectureUpdateResult Execute(UpdateArchitectureRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        architecture.Rename(request.Name);
        architectures.Save(architecture);
        return new ArchitectureUpdateResult(architecture.Id, architecture.Name);
    }
}
