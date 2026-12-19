namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class ComponentDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string BoundaryBindingId { get; init; } = string.Empty;
    public SourceFileDocument? SourceFile { get; init; }
    public List<PlaceholderValueDocument> PlaceholderValues { get; init; } = [];

    public Component ToDomain()
    {
        var component = new Component(
            Id,
            Name,
            BoundaryBindingId,
            SourceFile is null ? null : SourceFile.ToDomain());
        foreach (var valueDocument in PlaceholderValues)
        {
            component.SetPlaceholderValue(valueDocument.ToDomain());
        }

        return component;
    }

    public static ComponentDocument FromDomain(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return new ComponentDocument
        {
            Id = component.Id,
            Name = component.Name,
            BoundaryBindingId = component.BoundaryBindingId,
            SourceFile = component.SourceFile is null
                ? null
                : SourceFileDocument.FromDomain(component.SourceFile),
            PlaceholderValues = component.PlaceholderValues.Select(PlaceholderValueDocument.FromDomain).ToList()
        };
    }
}
