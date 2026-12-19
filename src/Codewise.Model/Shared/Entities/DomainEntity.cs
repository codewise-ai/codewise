namespace Codewise.Model.Shared;

/// <summary>
/// Abstract base class for all domain entities in the Codewise model.
/// Provides a unique identity (<see cref="Id"/>) and a mutable display name
/// (<see cref="Name"/>) that can be changed via <see cref="Rename"/>.
/// Inherit from this class for any domain concept that has identity and a name.
/// </summary>
public abstract class DomainEntity(string id, string name)
{
    public string Id { get; } = IdentifierSegment.Create(id, nameof(id)).Value;
    public string Name { get; private set; } = name;

    protected void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }
}
