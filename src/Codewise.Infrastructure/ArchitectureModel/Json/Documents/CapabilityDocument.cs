namespace Codewise.Infrastructure.ArchitectureModel;

/// <summary>Legacy schema v2 capability stored inside a capability type document.</summary>
public sealed class CapabilityDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ComponentId { get; init; } = string.Empty;
    public string SlotId { get; init; } = string.Empty;
}
