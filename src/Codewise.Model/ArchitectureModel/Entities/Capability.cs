using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// A capability is a cluster of components that together deliver one slice of product
/// value. Each component fills one slot of the owning capability type.
/// </summary>
public sealed class Capability : DomainEntity
{
    private readonly List<CapabilityComponent> _components;

    public Capability(string id, string name, IEnumerable<CapabilityComponent> components)
        : base(id, name)
    {
        _components = Normalize(components);
    }

    public IReadOnlyList<CapabilityComponent> Components => _components;

    internal void Update(string name, IReadOnlyList<CapabilityComponent> components)
    {
        var next = Normalize(components);
        Rename(name);
        _components.Clear();
        _components.AddRange(next);
    }

    private static List<CapabilityComponent> Normalize(
        IEnumerable<CapabilityComponent>? components)
    {
        ArgumentNullException.ThrowIfNull(components);
        var list = components.ToList();
        if (list.Count == 0)
        {
            throw new InvalidOperationException(
                "A capability must reference at least one component.");
        }

        if (list.Select(item => item.SlotId).Distinct(StringComparer.Ordinal).Count()
            != list.Count)
        {
            throw new InvalidOperationException(
                "A capability cannot reference more than one component for the same slot.");
        }

        return list;
    }
}
