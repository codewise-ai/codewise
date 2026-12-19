namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record CreateCapabilityTypeRequest(
    string ArchitectureId,
    string CapabilityTypeId,
    string Name,
    string? Cardinality = null);

public sealed record CapabilityTypeCreationResult(
    string ArchitectureId,
    string CapabilityTypeId,
    string Name,
    string Cardinality = CapabilityCardinalities.ManyValue);

/// <summary>
/// Creates a capability type with its basic identity and cardinality. Slots and capabilities
/// are added afterwards, and the type starts with no children.
/// </summary>
public sealed class CreateCapabilityType(IArchitectureRepository architectures)
{
    public CapabilityTypeCreationResult Execute(CreateCapabilityTypeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);

        var cardinality = CapabilityCardinalities.ParseOrMany(
            request.Cardinality, nameof(request.Cardinality));
        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        var capabilityType = architecture.CreateCapabilityType(
            request.CapabilityTypeId, request.Name, cardinality);
        architectures.Save(architecture);
        return new CapabilityTypeCreationResult(
            architecture.Id,
            request.CapabilityTypeId,
            request.Name,
            capabilityType.Cardinality.ToWire());
    }
}
