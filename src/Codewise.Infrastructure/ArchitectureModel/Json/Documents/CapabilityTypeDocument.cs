namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class CapabilityTypeDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Cardinality { get; init; }
    public List<CapabilitySlotDocument> Slots { get; init; } = [];

    /// <summary>
    /// Capabilities belong to a module; kept only for reading legacy documents.
    /// Current persistence reads them from the module and never restores them here.
    /// </summary>
    public List<CapabilityDocument> Capabilities { get; init; } = [];

    public CapabilityType ToDomain()
    {
        var capabilityType = new CapabilityType(
            Id,
            Name,
            CapabilityCardinalities.ParseOrMany(Cardinality, nameof(Cardinality)));
        foreach (var slotDocument in Slots)
        {
            capabilityType.AddSlot(slotDocument.ToDomain());
        }

        return capabilityType;
    }

    public static CapabilityTypeDocument FromDomain(CapabilityType capabilityType)
    {
        ArgumentNullException.ThrowIfNull(capabilityType);
        return new CapabilityTypeDocument
        {
            Id = capabilityType.Id,
            Name = capabilityType.Name,
            Cardinality = capabilityType.Cardinality.ToWire(),
            Slots = capabilityType.Slots.Select(CapabilitySlotDocument.FromDomain).ToList(),
            Capabilities = []
        };
    }
}
