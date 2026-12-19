using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// A placeholder value a capability type forces on the component that fills its slot.
/// The model tracks the value identity and its content hash; the value content lives in the
/// placeholder-value store under the capability slot's conventional directory.
/// </summary>
public sealed record CapabilitySlotPlaceholderValue
{
    public CapabilitySlotPlaceholderValue(string id, string sha256)
    {
        Id = IdentifierSegment.Create(id, nameof(id)).Value;
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256);
        Sha256 = sha256;
    }

    public string Id { get; }
    public string Sha256 { get; }
}
