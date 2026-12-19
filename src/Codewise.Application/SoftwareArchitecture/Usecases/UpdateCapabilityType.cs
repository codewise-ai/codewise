namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record UpdateCapabilityTypeRequest(
    string ArchitectureId,
    string CapabilityTypeId,
    string Name,
    string? Cardinality = null);

/// <summary>Updates a capability type's name and cardinality.</summary>
public sealed class UpdateCapabilityType(IArchitectureRepository architectures)
{
    public CapabilityTypeCreationResult Execute(UpdateCapabilityTypeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);

        var architecture = architectures.LoadArchitecture(request.ArchitectureId);
        var existing = architecture.FindCapabilityType(request.CapabilityTypeId);
        var cardinality = string.IsNullOrWhiteSpace(request.Cardinality)
            ? existing.Cardinality
            : CapabilityCardinalities.Parse(request.Cardinality, nameof(request.Cardinality));
        var capabilityType = architecture.UpdateCapabilityType(
            request.CapabilityTypeId, request.Name, cardinality);
        architectures.Save(architecture);
        return new CapabilityTypeCreationResult(
            architecture.Id,
            capabilityType.Id,
            capabilityType.Name,
            capabilityType.Cardinality.ToWire());
    }
}
