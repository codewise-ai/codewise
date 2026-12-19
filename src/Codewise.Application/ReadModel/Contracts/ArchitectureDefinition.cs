namespace Codewise.Application.ReadModel.Contracts;

/// <summary>
/// A standalone architecture in the read model: its structure, without the modules that
/// point at it. Modules expose <c>architectureId</c> to link back.
/// </summary>
public sealed class ArchitectureDefinition(string key, string id, string name)
    : ArchitectureModelItem(key, id, name, "Architecture")
{
    public IReadOnlyList<ArchitectureLayer> Layers { get; internal set; } = [];
    public IReadOnlyList<ArchitectureCapabilityType> CapabilityTypes { get; internal set; } = [];
}
