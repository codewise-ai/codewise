namespace Codewise.Application.Workspace.Usecases;

public sealed record CheckRecipeRequest(string RecipeId);

/// <summary>
/// Read-only validation of a recipe against the current workspace model. It reports issues
/// and the planned target status; it never writes the model or sources.
/// </summary>
public sealed class CheckRecipe(
    IRecipeStore recipes,
    IModuleRepository modules,
    IPlaceholderValueStore values)
{
    public RecipeCheckResult Execute(CheckRecipeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var recipe = recipes.Find(request.RecipeId)
            ?? throw new KeyNotFoundException($"Recipe '{request.RecipeId}' was not found.");
        var issues = new List<RecipeCheckIssue>();
        var items = new List<RecipeCheckItem>();
        var moduleIndex = RecipeComponentResolver.ReadModules(modules);

        for (var capabilityIndex = 0; capabilityIndex < recipe.Capabilities.Count; capabilityIndex++)
        {
            CheckCapability(
                recipe,
                recipe.Capabilities[capabilityIndex],
                $"capabilities[{capabilityIndex}]",
                moduleIndex,
                issues,
                items);
        }

        return new RecipeCheckResult(
            recipe.Id,
            issues.All(issue => issue.Severity != "error"),
            issues,
            items);
    }

    private void CheckCapability(
        Recipe recipe,
        RecipeCapability capability,
        string path,
        IReadOnlyDictionary<string, Module> moduleIndex,
        List<RecipeCheckIssue> issues,
        List<RecipeCheckItem> items)
    {
        if (!moduleIndex.TryGetValue(capability.Module, out var module))
        {
            Error(issues, path, $"Module '{capability.Module}' was not found.");
            items.Add(new RecipeCheckItem(
                capability.Module,
                capability.CapabilityTypeId,
                capability.Id,
                null,
                RecipeWire.ToWire(capability.Action),
                "invalid",
                "Module not found."));
            return;
        }

        var capabilityType = module.CapabilityTypes
            .SingleOrDefault(type => type.Id == capability.CapabilityTypeId);
        if (capabilityType is null)
        {
            Error(
                issues,
                path,
                $"Capability type '{capability.CapabilityTypeId}' was not found in module '{module.Id}'.");
            items.Add(new RecipeCheckItem(
                capability.Module,
                capability.CapabilityTypeId,
                capability.Id,
                null,
                RecipeWire.ToWire(capability.Action),
                "invalid",
                "Capability type not found."));
            return;
        }

        var capabilityExists = capabilityType.FindCapability(capability.Id) is not null;
        var capabilityStatus = TargetStatus(capability.Action, capabilityExists);
        var capabilityMessage = capabilityStatus switch
        {
            "conflict" => "Capability already exists.",
            "missing" => "Capability does not exist.",
            "create" => "Capability will be created.",
            _ => "Capability exists."
        };
        if (capabilityStatus is "conflict" or "missing")
        {
            Error(issues, path, capabilityMessage);
        }

        if (capability.Action != RecipeAction.Remove && capability.Components.Count == 0)
        {
            Error(issues, path, "Capability must reference at least one component.");
        }

        items.Add(new RecipeCheckItem(
            capability.Module,
            capability.CapabilityTypeId,
            capability.Id,
            null,
            RecipeWire.ToWire(capability.Action),
            capabilityStatus,
            capabilityMessage));

        for (var componentIndex = 0; componentIndex < capability.Components.Count; componentIndex++)
        {
            CheckComponent(
                recipe,
                module,
                capability,
                capabilityType,
                capability.Components[componentIndex],
                $"{path}.components[{componentIndex}]",
                issues,
                items);
        }
    }

    private void CheckComponent(
        Recipe recipe,
        Module module,
        RecipeCapability capability,
        CapabilityType capabilityType,
        RecipeComponent component,
        string path,
        List<RecipeCheckIssue> issues,
        List<RecipeCheckItem> items)
    {
        var errors = new List<string>();
        ResolvedRecipeComponent? resolution;
        try
        {
            resolution = RecipeComponentResolver.Resolve(module, capabilityType, component, errors);
        }
        catch (Exception exception) when (
            exception is KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            resolution = null;
            errors.Add(exception.Message);
        }

        foreach (var error in errors)
        {
            Error(issues, path, error);
        }

        var status = resolution is null ? "invalid" : "unknown";
        string message = resolution is null ? "Placement could not be resolved." : string.Empty;
        if (resolution is not null)
        {
            var existing = TryFindComponent(
                module, resolution.LayerId, resolution.ComponentTypeId, component.ComponentId);
            var exists = existing is not null;
            status = TargetStatus(component.Action, exists);
            message = status switch
            {
                "conflict" => $"Component '{component.ComponentId}' already exists.",
                "missing" => $"Component '{component.ComponentId}' does not exist.",
                "create" => $"Component '{component.ComponentId}' will be created.",
                _ => $"Component '{component.ComponentId}' exists."
            };
            if (status is "conflict" or "missing")
            {
                Error(issues, path, message);
            }

            foreach (var value in component.PlaceholderValues)
            {
                var placeholder = RecipeComponentResolver.FindPlaceholder(resolution, value.Id);
                if (placeholder is null)
                {
                    Error(
                        issues,
                        path,
                        $"Placeholder '{value.Id}' is not declared by component type '{resolution.ComponentTypeId}'.");
                    continue;
                }

                var key = RecipeComponentResolver.ValueKey(
                    recipe.Id, capability, component, placeholder.Id);
                PlaceholderValueAsset? asset;
                try
                {
                    asset = values.Read(key, placeholder);
                }
                catch (Exception exception) when (
                    exception is IOException or InvalidOperationException or ArgumentException)
                {
                    Error(
                        issues,
                        path,
                        $"Placeholder '{placeholder.Id}' stored value could not be read: {exception.Message}");
                    continue;
                }

                if (asset is null)
                {
                    Error(
                        issues,
                        path,
                        $"Placeholder '{placeholder.Id}' has no stored value.");
                }
                else if (!string.Equals(asset.Sha256, value.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    Error(
                        issues,
                        path,
                        $"Placeholder '{placeholder.Id}' stored value hash does not match the recipe.");
                }

                var forced = resolution.Slot?.PlaceholderValues
                    .SingleOrDefault(item => item.Id == placeholder.Id);
                if (forced is not null
                    && !string.Equals(forced.Sha256, value.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    Error(
                        issues,
                        path,
                        $"Slot '{resolution.Slot!.Id}' forces placeholder '{placeholder.Id}', so the recipe value must match the slot value.");
                }
            }
        }

        items.Add(new RecipeCheckItem(
            capability.Module,
            capability.CapabilityTypeId,
            capability.Id,
            component.ComponentId,
            RecipeWire.ToWire(component.Action),
            status,
            message));
    }

    private static Component? TryFindComponent(
        Module module,
        string layerId,
        string componentTypeId,
        string componentId)
    {
        try
        {
            return module.FindComponent(layerId, componentTypeId, componentId);
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
    }

    private static string TargetStatus(RecipeAction action, bool exists) => action switch
    {
        RecipeAction.Add => exists ? "conflict" : "create",
        RecipeAction.Update => exists ? "exists" : "missing",
        RecipeAction.Remove => exists ? "exists" : "missing",
        _ => "invalid"
    };

    private static void Error(List<RecipeCheckIssue> issues, string path, string message) =>
        issues.Add(new RecipeCheckIssue(path, "error", message));
}
