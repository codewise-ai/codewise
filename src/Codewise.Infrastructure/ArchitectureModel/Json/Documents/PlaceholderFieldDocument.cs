namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class PlaceholderFieldDocument
{
    public string Id { get; init; } = string.Empty;
    public string? Name { get; init; }
    public string ValueType { get; init; } = string.Empty;
    public bool Required { get; init; }
    public bool Many { get; init; }
    public List<PlaceholderFieldDocument> Fields { get; init; } = [];

    public PlaceholderField ToDomain() =>
        new(
            Id,
            Name,
            PlaceholderValueKinds.Parse(ValueType, $"Placeholder field '{Id}'"),
            Required,
            Many,
            Fields.Select(static field => field.ToDomain()).ToArray());

    public static PlaceholderFieldDocument FromDomain(PlaceholderField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        return new PlaceholderFieldDocument
        {
            Id = field.Id,
            Name = field.Name,
            ValueType = field.Kind.ToWireValue(),
            Required = field.Required,
            Many = field.Many,
            Fields = (field.Fields ?? []).Select(PlaceholderFieldDocument.FromDomain).ToList()
        };
    }
}
