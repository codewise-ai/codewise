using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a placeholder inside a component type.</summary>
public sealed record PlaceholderKey
{
    private PlaceholderKey(ComponentTypeKey componentType, string placeholderId)
    {
        ComponentType = componentType;
        PlaceholderId = IdentifierSegment.Create(placeholderId, nameof(placeholderId)).Value;
    }

    public ComponentTypeKey ComponentType { get; }
    public string PlaceholderId { get; }

    public static PlaceholderKey Create(ComponentTypeKey componentType, string placeholderId) =>
        new(componentType, placeholderId);

    public string ToStorageKey() =>
        $"{ComponentType.ToStorageKey()}/@PLACEHOLDERS/{PlaceholderId}";
}
