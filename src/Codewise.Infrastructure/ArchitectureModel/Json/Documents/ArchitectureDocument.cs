namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>
/// The persisted representation of one standalone <see cref="Architecture"/>: layers,
/// component types and capability types. Components and capabilities are not part of it.
/// </summary>
public sealed class ArchitectureDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public List<LayerDocument> Layers { get; init; } = [];
    public List<CapabilityTypeDocument> CapabilityTypes { get; init; } = [];

    public Architecture ToDomain()
    {
        var architecture = new Architecture(Id, Name);
        foreach (var layerDocument in Layers)
        {
            architecture.AddLayer(layerDocument.ToDomain());
        }

        foreach (var capabilityTypeDocument in CapabilityTypes)
        {
            architecture.RestoreCapabilityType(capabilityTypeDocument.ToDomain());
        }

        return architecture;
    }

    public static ArchitectureDocument FromDomain(Architecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        return new ArchitectureDocument
        {
            Id = architecture.Id,
            Name = architecture.Name,
            Layers = architecture.Layers.Select(LayerDocument.FromDomain).ToList(),
            CapabilityTypes = architecture.CapabilityTypes
                .Select(CapabilityTypeDocument.FromDomain)
                .ToList()
        };
    }
}
