using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>Identity of a stored placeholder value: its owner plus the placeholder id.</summary>
public sealed record PlaceholderValueKey
{
    private PlaceholderValueKey(PlaceholderValueOwner owner, string placeholderId)
    {
        Owner = owner ?? throw new ArgumentNullException(nameof(owner));
        PlaceholderId = IdentifierSegment.Create(placeholderId, nameof(placeholderId)).Value;
    }

    public PlaceholderValueOwner Owner { get; }
    public string PlaceholderId { get; }

    public static PlaceholderValueKey Create(PlaceholderValueOwner owner, string placeholderId) =>
        new(owner, placeholderId);

    public static PlaceholderValueKey Create(ComponentKey component, string placeholderId) =>
        new(new PlaceholderValueOwner.ComponentOwner(component, component.ComponentType), placeholderId);

    public static PlaceholderValueKey Create(
        ComponentKey component,
        ComponentTypeKey componentType,
        string placeholderId) =>
        new(new PlaceholderValueOwner.ComponentOwner(component, componentType), placeholderId);

    public static PlaceholderValueKey Create(
        string architectureId,
        string capabilityTypeId,
        string slotId,
        string placeholderId) =>
        new(
            new PlaceholderValueOwner.CapabilitySlotOwner(architectureId, capabilityTypeId, slotId),
            placeholderId);

    public static PlaceholderValueKey CreateRecipeComponent(
        string recipeId,
        string moduleId,
        string boundaryId,
        string componentId,
        string? slotId,
        string? layerId,
        string placeholderId) =>
        new(
            new PlaceholderValueOwner.RecipeComponentOwner(
                recipeId, moduleId, boundaryId, componentId, slotId, layerId),
            placeholderId);

    public ComponentKey ComponentKey =>
        Owner is PlaceholderValueOwner.ComponentOwner component
            ? component.Component
            : throw new InvalidOperationException(
                $"Placeholder value '{PlaceholderId}' is not owned by a component.");

    public string ToStorageKey()
    {
        return Owner switch
        {
            PlaceholderValueOwner.ComponentOwner component =>
                $"{component.Component.ToStorageKey(component.ComponentType)}/@PLACEHOLDERVALUES/{PlaceholderId}",
            PlaceholderValueOwner.CapabilitySlotOwner slot =>
                $"{CapabilitySlotKey.Create(CapabilityTypeKey.Create(slot.ArchitectureId, slot.CapabilityTypeId), slot.SlotId).ToStorageKey()}/@PLACEHOLDERVALUES/{PlaceholderId}",
            PlaceholderValueOwner.RecipeComponentOwner recipe =>
                $"{RecipeKey.Create(recipe.RecipeId).ToStorageKey()}/@MODULES/{recipe.ModuleId}/@BOUNDARIES/{recipe.BoundaryId}/@COMPONENTS/{recipe.ComponentId}/@PLACEHOLDERVALUES/{PlaceholderId}",
            _ => throw new InvalidOperationException(
                $"Placeholder value '{PlaceholderId}' has an unsupported owner.")
        };
    }
}
