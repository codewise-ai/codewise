namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class PlaceholderDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ValueType { get; init; } = string.Empty;
    public bool Many { get; init; }
    public List<PlaceholderFieldDocument> Fields { get; init; } = [];

    public ComponentPlaceholder ToDomain() =>
        new(
            Id,
            Name,
            PlaceholderValueKinds.Parse(ValueType, $"Placeholder '{Id}'"),
            Many,
            Fields.Select(static field => field.ToDomain()).ToArray());

    public static PlaceholderDocument FromDomain(ComponentPlaceholder placeholder)
    {
        ArgumentNullException.ThrowIfNull(placeholder);
        return new PlaceholderDocument
        {
            Id = placeholder.Id,
            Name = placeholder.Name,
            ValueType = placeholder.Kind.ToWireValue(),
            Many = placeholder.Many,
            Fields = (placeholder.Fields ?? []).Select(PlaceholderFieldDocument.FromDomain).ToList()
        };
    }
}
