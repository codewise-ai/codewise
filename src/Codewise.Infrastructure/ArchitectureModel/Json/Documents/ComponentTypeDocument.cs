namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class ComponentTypeDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Kind { get; init; } = string.Empty;
    public string? FilePathTemplate { get; init; }
    public bool IsIncomplete { get; init; }
    public bool RequiresTemplate { get; init; }
    public string? Cardinality { get; init; }
    public string? BaseComponentType { get; init; }
    public List<PlaceholderDocument> Placeholders { get; init; } = [];
    public List<ComponentDocument> Components { get; init; } = [];

    public ComponentType ToDomain()
    {
        var componentType = new ComponentType(
            Id,
            Name,
            Kind,
            string.IsNullOrWhiteSpace(FilePathTemplate) ? null : FilePathTemplate,
            string.IsNullOrWhiteSpace(BaseComponentType)
                ? null
                : ComponentTypeKey.Parse(BaseComponentType, nameof(BaseComponentType)),
            IsIncomplete,
            RequiresTemplate,
            string.IsNullOrWhiteSpace(Cardinality)
                ? null
                : ComponentCardinalities.Parse(Cardinality, nameof(Cardinality)));
        foreach (var placeholderDocument in Placeholders)
        {
            componentType.AddPlaceholder(placeholderDocument.ToDomain());
        }

        foreach (var componentDocument in Components)
        {
            componentType.AddComponent(componentDocument.ToDomain());
        }

        return componentType;
    }

    public static ComponentTypeDocument FromDomain(ComponentType componentType)
    {
        ArgumentNullException.ThrowIfNull(componentType);
        return new ComponentTypeDocument
        {
            Id = componentType.Id,
            Name = componentType.Name,
            Kind = componentType.Kind,
            FilePathTemplate = componentType.FilePathTemplate,
            IsIncomplete = componentType.IsIncomplete,
            RequiresTemplate = componentType.RequiresTemplate,
            Cardinality = componentType.DeclaredCardinality?.ToWire(),
            BaseComponentType = componentType.BaseComponentType?.ToString(),
            Placeholders = componentType.Placeholders.Select(PlaceholderDocument.FromDomain).ToList(),
            // Components belong to a module, not to the architecture, so they are never
            // written here. The property stays for reading schema v2 documents.
            Components = []
        };
    }
}
