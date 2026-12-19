using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>A placeholder declared by a component type, together with the shape of its value.</summary>
public sealed record ComponentPlaceholder
{
    public ComponentPlaceholder(
        string Id,
        string Name,
        PlaceholderValueKind Kind,
        bool Many,
        IReadOnlyList<PlaceholderField> Fields)
    {
        this.Id = IdentifierSegment.Create(Id, nameof(Id)).Value;
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        this.Name = Name;
        this.Kind = Kind;
        this.Many = Many;
        this.Fields = Fields;
    }

    public string Id { get; }
    public string Name { get; }
    public PlaceholderValueKind Kind { get; }
    public bool Many { get; }
    public IReadOnlyList<PlaceholderField> Fields { get; }
}
