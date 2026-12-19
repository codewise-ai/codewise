namespace Codewise.Application.Workspace.Usecases;

/// <summary>Resolved placement and placeholder declarations of one planned component.</summary>
internal sealed record ResolvedRecipeComponent(
    Module Module,
    CapabilityType CapabilityType,
    ComponentTypeKey ComponentType,
    CapabilitySlot? Slot,
    IReadOnlyList<ComponentPlaceholder> Declared)
{
    public string LayerId => ComponentType.LayerId;
    public string ComponentTypeId => ComponentType.ComponentTypeId;
}

/// <summary>
/// Resolves a recipe capability/component against the current workspace model and reports
/// human-readable validation problems instead of throwing at the first inconsistency.
/// </summary>
internal static class RecipeComponentResolver
{
    public static IReadOnlyDictionary<string, Module> ReadModules(IModuleRepository modules)
    {
        try
        {
            return modules.Read()
                .GroupBy(module => module.Id, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        }
        catch (Exception)
        {
            return modules.Load()
                .GroupBy(module => module.Id, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        }
    }

    public static Module? FindModule(IModuleRepository modules, string moduleId) =>
        ReadModules(modules).GetValueOrDefault(moduleId);

    public static ResolvedRecipeComponent? Resolve(
        Module module,
        CapabilityType capabilityType,
        RecipeComponent component,
        List<string> errors)
    {
        CapabilitySlot? slot = null;
        string layerId;
        string componentTypeId;

        if (component.SlotId is not null)
        {
            slot = capabilityType.Slots.SingleOrDefault(item => item.Id == component.SlotId);
            if (slot is null)
            {
                errors.Add(
                    $"Slot '{component.SlotId}' was not found in capability type '{capabilityType.Id}'.");
                return null;
            }

            if (string.IsNullOrWhiteSpace(slot.ComponentTypeId))
            {
                errors.Add(
                    $"Slot '{slot.Id}' in capability type '{capabilityType.Id}' does not declare a component type.");
                return null;
            }

            if (!ComponentTypeKey.TryParse(slot.ComponentTypeId, out var parsedSlotType)
                || parsedSlotType is null)
            {
                errors.Add(
                    $"Slot '{slot.Id}' declares an invalid component type '{slot.ComponentTypeId}'.");
                return null;
            }

            if (!string.Equals(
                    parsedSlotType.ArchitectureId,
                    module.ArchitectureId,
                    StringComparison.Ordinal))
            {
                errors.Add(
                    $"Slot '{slot.Id}' requires component type '{parsedSlotType}', which belongs to another architecture.");
                return null;
            }

            layerId = parsedSlotType.LayerId;
            componentTypeId = parsedSlotType.ComponentTypeId;
            if (component.LayerId is not null
                && !string.Equals(component.LayerId, layerId, StringComparison.Ordinal))
            {
                errors.Add(
                    $"Component '{component.ComponentId}' declares layer '{component.LayerId}', "
                    + $"but slot '{slot.Id}' requires layer '{layerId}'.");
            }

            if (component.ComponentTypeId is not null
                && !string.Equals(component.ComponentTypeId, componentTypeId, StringComparison.Ordinal))
            {
                errors.Add(
                    $"Component '{component.ComponentId}' declares component type '{component.ComponentTypeId}', "
                    + $"but slot '{slot.Id}' requires '{componentTypeId}'.");
            }
        }
        else
        {
            layerId = component.LayerId
                ?? throw new InvalidOperationException(
                    $"Component '{component.ComponentId}' has neither slotId nor layerId.");
            componentTypeId = component.ComponentTypeId ?? string.Empty;
            if (componentTypeId.Length == 0)
            {
                var matches = FindExistingComponentTypes(module, layerId, component.ComponentId);
                if (matches.Count == 1)
                {
                    componentTypeId = matches[0];
                }
                else if (matches.Count > 1)
                {
                    errors.Add(
                        $"Component '{component.ComponentId}' matches more than one component type in layer "
                        + $"'{layerId}'; declare componentTypeId explicitly.");
                    return null;
                }
                else
                {
                    errors.Add(
                        $"Component '{component.ComponentId}' has no slotId, so componentTypeId is required.");
                    return null;
                }
            }
        }

        Layer? layer;
        ComponentType? type;
        try
        {
            layer = module.FindLayer(layerId);
            type = layer.FindComponentType(componentTypeId);
        }
        catch (KeyNotFoundException exception)
        {
            errors.Add(exception.Message);
            return null;
        }

        // A boundary binding is always explicit and must exist on the target module.
        if (!module.BoundaryBindings.Any(
                binding => string.Equals(binding.Id, component.BoundaryId, StringComparison.Ordinal)))
        {
            errors.Add(
                $"Boundary binding '{component.BoundaryId}' was not found in module '{module.Id}'.");
        }

        var hierarchy = module.GetComponentTypeHierarchy(layerId, componentTypeId);
        var typeKey = ComponentTypeKey.Create(module.ArchitectureId, layerId, componentTypeId);
        return new ResolvedRecipeComponent(
            module,
            capabilityType,
            typeKey,
            slot,
            type.EffectivePlaceholders(hierarchy));
    }

    public static ComponentPlaceholder? FindPlaceholder(
        ResolvedRecipeComponent resolution,
        string placeholderId) =>
        resolution.Declared.SingleOrDefault(placeholder => placeholder.Id == placeholderId);

    public static PlaceholderValueKey ValueKey(
        string recipeId,
        RecipeCapability capability,
        RecipeComponent component,
        string placeholderId) =>
        PlaceholderValueKey.CreateRecipeComponent(
            recipeId,
            capability.Module,
            component.BoundaryId,
            component.ComponentId,
            component.SlotId,
            component.LayerId,
            placeholderId);

    private static List<string> FindExistingComponentTypes(
        Module module,
        string layerId,
        string componentId)
    {
        var layer = module.Layers.SingleOrDefault(item => item.Id == layerId);
        if (layer is null)
        {
            return [];
        }

        return layer.ComponentTypes
            .Where(type => type.Components.Any(item => item.Id == componentId))
            .Select(type => type.Id)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}
