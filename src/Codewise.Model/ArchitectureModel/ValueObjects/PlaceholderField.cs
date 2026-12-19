using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>A declared member of a structured placeholder value.</summary>
public sealed record PlaceholderField
{
    public PlaceholderField(
        string Id,
        string? Name,
        PlaceholderValueKind Kind,
        bool Required,
        bool Many,
        IReadOnlyList<PlaceholderField> Fields)
    {
        this.Id = TemplateMemberName.Create(
            Id,
            nameof(Id),
            $"Placeholder field id '{Id}' must be a lowercase kebab-case identifier "
            + "(for example, domain-entity).").Value;
        this.Name = Name;
        this.Kind = Kind;
        this.Required = Required;
        this.Many = Many;
        this.Fields = Fields;
    }

    public string Id { get; }
    public string? Name { get; }
    public PlaceholderValueKind Kind { get; }
    public bool Required { get; }
    public bool Many { get; }
    public IReadOnlyList<PlaceholderField> Fields { get; }
}
