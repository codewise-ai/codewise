namespace Codewise.Application.Workspace.Usecases;

internal static class RecipeMapper
{
    public static RecipeSummary ToSummary(Recipe recipe) =>
        new(
            recipe.Id,
            recipe.Name,
            RecipeWire.ToWire(recipe.State),
            recipe.Capabilities.Count,
            recipe.Capabilities.Sum(capability => capability.Components.Count),
            recipe.Capabilities
                .Select(capability => capability.Module)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(module => module, StringComparer.Ordinal)
                .ToArray());

    public static RecipeDetails ToDetails(
        Recipe recipe,
        IModuleRepository modules,
        IPlaceholderValueStore values,
        IPlaceholderValueFormat format,
        PlaceholderValueBinder binder)
    {
        var moduleIndex = RecipeComponentResolver.ReadModules(modules);
        return new RecipeDetails(
            recipe.Id,
            recipe.Name,
            RecipeWire.ToWire(recipe.State),
            recipe.SpecificationKey,
            recipe.Capabilities.Select(capability =>
                ToCapabilityDetails(recipe, capability, moduleIndex, values, format, binder)).ToArray());
    }

    public static Recipe Build(
        string recipeId,
        RecipeUpdateRequest update,
        Recipe? existing)
    {
        ArgumentNullException.ThrowIfNull(update);
        var state = string.IsNullOrWhiteSpace(update.State)
            ? existing?.State ?? RecipeState.Pending
            : RecipeWire.ParseState(update.State);
        var name = string.IsNullOrWhiteSpace(update.Name) ? existing?.Name : update.Name.Trim();
        IReadOnlyList<RecipeCapability> capabilities;
        if (update.Capabilities is null)
        {
            capabilities = existing?.Capabilities ?? [];
        }
        else
        {
            var existingComponents = new Dictionary<string, IReadOnlyList<PlaceholderValue>>(StringComparer.Ordinal);
            foreach (var capability in existing?.Capabilities ?? [])
            {
                foreach (var component in capability.Components)
                {
                    existingComponents[ComponentLocator(capability, component)] = component.PlaceholderValues;
                }
            }

            var built = new List<RecipeCapability>();
            foreach (var capability in update.Capabilities)
            {
                ArgumentNullException.ThrowIfNull(capability);
                var module = Require(capability.Module, "module");
                var action = RecipeWire.ParseAction(capability.Action);
                var id = Require(capability.Id, "capability id");
                var capabilityTypeId = Require(capability.CapabilityTypeId, "capabilityTypeId");
                var components = new List<RecipeComponent>();
                foreach (var component in capability.Components ?? [])
                {
                    ArgumentNullException.ThrowIfNull(component);
                    var componentAction = RecipeWire.ParseAction(component.Action);
                    var componentId = Require(component.ComponentId, "componentId");
                    var boundaryId = Require(component.BoundaryId, "boundaryId");
                    var slotId = Normalize(component.SlotId);
                    var layerId = Normalize(component.LayerId);
                    var componentTypeId = Normalize(component.ComponentTypeId);
                    var temporaryCapability = new RecipeCapability(
                        module, action, id, capabilityTypeId, capability.Name);
                    var temporaryComponent = new RecipeComponent(
                        componentId, componentAction, boundaryId, slotId, layerId, componentTypeId,
                        component.Name);
                    IReadOnlyList<PlaceholderValue> placeholderValues;
                    if (component.PlaceholderValues is null)
                    {
                        placeholderValues = existingComponents
                            .GetValueOrDefault(ComponentLocator(temporaryCapability, temporaryComponent))
                            ?? [];
                    }
                    else
                    {
                        placeholderValues = component.PlaceholderValues
                            .Select(value =>
                            {
                                ArgumentNullException.ThrowIfNull(value);
                                return new PlaceholderValue(
                                    Require(value.Id, "placeholder value id"),
                                    Require(value.Sha256, "placeholder value sha256"));
                            })
                            .ToArray();
                    }

                    components.Add(new RecipeComponent(
                        componentId,
                        componentAction,
                        boundaryId,
                        slotId,
                        layerId,
                        componentTypeId,
                        component.Name,
                        placeholderValues));
                }

                built.Add(new RecipeCapability(
                    module,
                    action,
                    id,
                    capabilityTypeId,
                    capability.Name,
                    components));
            }

            capabilities = built;
        }

        return new Recipe(recipeId, state, capabilities, name);
    }

    private static RecipeCapabilityDetails ToCapabilityDetails(
        Recipe recipe,
        RecipeCapability capability,
        IReadOnlyDictionary<string, Module> moduleIndex,
        IPlaceholderValueStore values,
        IPlaceholderValueFormat format,
        PlaceholderValueBinder binder)
    {
        return new RecipeCapabilityDetails(
            capability.Module,
            RecipeWire.ToWire(capability.Action),
            capability.Id,
            capability.Name,
            capability.CapabilityTypeId,
            capability.Components.Select(component => ToComponentDetails(
                recipe, capability, component, moduleIndex, values, format, binder)).ToArray());
    }

    private static RecipeComponentDetails ToComponentDetails(
        Recipe recipe,
        RecipeCapability capability,
        RecipeComponent component,
        IReadOnlyDictionary<string, Module> moduleIndex,
        IPlaceholderValueStore values,
        IPlaceholderValueFormat format,
        PlaceholderValueBinder binder)
    {
        ResolvedRecipeComponent? resolution = null;
        if (moduleIndex.TryGetValue(capability.Module, out var module))
        {
            var capabilityType = module.CapabilityTypes
                .SingleOrDefault(type => type.Id == capability.CapabilityTypeId);
            if (capabilityType is not null)
            {
                var errors = new List<string>();
                resolution = RecipeComponentResolver.Resolve(module, capabilityType, component, errors);
                if (errors.Count > 0)
                {
                    resolution = null;
                }
            }
        }

        var stored = component.PlaceholderValues.ToDictionary(
            value => value.Id,
            StringComparer.Ordinal);
        var details = new List<RecipePlaceholderValueDetails>();
        if (resolution is not null)
        {
            foreach (var placeholder in resolution.Declared)
            {
                stored.TryGetValue(placeholder.Id, out var tracked);
                var asset = TryReadValue(
                    values,
                    RecipeComponentResolver.ValueKey(recipe.Id, capability, component, placeholder.Id),
                    placeholder);
                details.Add(new RecipePlaceholderValueDetails(
                    placeholder.Id,
                    asset is null ? null : format.Format(asset.Value, placeholder),
                    asset?.Sha256 ?? tracked?.Sha256));
            }
        }

        foreach (var value in component.PlaceholderValues)
        {
            if (details.Any(item => item.Id == value.Id))
            {
                continue;
            }

            var asset = TryReadValue(
                values,
                RecipeComponentResolver.ValueKey(recipe.Id, capability, component, value.Id),
                null);
            details.Add(new RecipePlaceholderValueDetails(
                value.Id,
                asset is null ? null : FormatRaw(asset.Value),
                asset?.Sha256 ?? value.Sha256));
        }

        return new RecipeComponentDetails(
            RecipeWire.ToWire(component.Action),
            component.ComponentId,
            component.Name,
            component.BoundaryId,
            component.SlotId,
            resolution?.LayerId ?? component.LayerId,
            resolution?.ComponentTypeId ?? component.ComponentTypeId,
            details);
    }

    private static PlaceholderValueAsset? TryReadValue(
        IPlaceholderValueStore values,
        PlaceholderValueKey key,
        ComponentPlaceholder? placeholder)
    {
        try
        {
            return values.Read(key, placeholder);
        }
        catch (Exception exception) when (
            exception is IOException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    private static string FormatRaw(object? value) =>
        value switch
        {
            null => string.Empty,
            string text => text,
            IReadOnlyDictionary<string, object?> map => string.Join(
                ", ",
                map.Select(pair => $"{pair.Key}: {pair.Value}")),
            IEnumerable<object?> list => string.Join(", ", list.Select(item => item?.ToString() ?? string.Empty)),
            _ => value.ToString() ?? string.Empty
        };

    private static string ComponentLocator(
        RecipeCapability capability,
        RecipeComponent component) =>
        $"{capability.Module}\n{capability.CapabilityTypeId}\n{capability.Id}\n{component.BoundaryId}\n{component.Placement}\n{component.ComponentId}";

    private static string Require(string? value, string subject)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"The {subject} is required.");
        }

        return value.Trim();
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
