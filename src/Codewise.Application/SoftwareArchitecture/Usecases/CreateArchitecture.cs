namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record CreateArchitectureRequest(string ArchitectureId, string Name);

public sealed record ArchitectureCreationResult(string ArchitectureId, string Name);

/// <summary>Creates a standalone architecture that no module needs to own.</summary>
public sealed class CreateArchitecture(IArchitectureRepository architectures)
{
    public ArchitectureCreationResult Execute(CreateArchitectureRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);

        if (architectures.Exists(request.ArchitectureId))
        {
            throw new InvalidOperationException(
                $"Architecture '{request.ArchitectureId}' already exists.");
        }

        var architecture = new Architecture(request.ArchitectureId, request.Name);
        architectures.Save(architecture);
        return new ArchitectureCreationResult(architecture.Id, architecture.Name);
    }
}