namespace Codewise.Application.Workspace.Usecases;

public sealed record SetRecipePlaceholderValueRequest(
    string RecipeId,
    string Module,
    string CapabilityTypeId,
    string CapabilityId,
    string ComponentId,
    string PlaceholderId,
    SpecificationUpdate Update);

public sealed class SetRecipePlaceholderValue(
    IRecipeStore recipes,
    IModuleRepository modules,
    IPlaceholderValueStore values,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder)
{
    public RecipePlaceholderValueContent Execute(SetRecipePlaceholderValueRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var recipe = recipes.Find(request.RecipeId)
            ?? throw new KeyNotFoundException($"Recipe '{request.RecipeId}' was not found.");
        var capability = recipe.Capabilities.SingleOrDefault(item =>
                item.Module == request.Module
                && item.CapabilityTypeId == request.CapabilityTypeId
                && item.Id == request.CapabilityId)
            ?? throw new KeyNotFoundException(
                $"Capability '{request.Module}/{request.CapabilityTypeId}/{request.CapabilityId}' was not found in recipe '{recipe.Id}'.");
        var component = capability.Components.SingleOrDefault(item =>
                item.ComponentId == request.ComponentId)
            ?? throw new KeyNotFoundException(
                $"Component '{request.ComponentId}' was not found in recipe capability '{capability.Id}'.");
        var module = RecipeComponentResolver.FindModule(modules, capability.Module)
            ?? throw new KeyNotFoundException($"Module '{capability.Module}' was not found.");
        var capabilityType = module.CapabilityTypes.SingleOrDefault(item => item.Id == capability.CapabilityTypeId)
            ?? throw new KeyNotFoundException(
                $"Capability type '{capability.CapabilityTypeId}' was not found in module '{module.Id}'.");
        var errors = new List<string>();
        var resolution = RecipeComponentResolver.Resolve(module, capabilityType, component, errors)
            ?? throw new InvalidOperationException(string.Join("; ", errors));
        var placeholder = RecipeComponentResolver.FindPlaceholder(resolution, request.PlaceholderId)
            ?? throw new KeyNotFoundException(
                $"Placeholder '{request.PlaceholderId}' is not declared by component type '{resolution.ComponentTypeId}'.");

        if (!format.TryParse(
                request.Update.Content,
                $"placeholders[\"{placeholder.Id}\"]",
                out var parsed,
                out var parseErrors)
            || parseErrors.Count > 0)
        {
            throw new InvalidOperationException(string.Join("; ", parseErrors));
        }

        var binding = binder.Bind(
            [placeholder],
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [placeholder.Id] = parsed
            });
        if (!binding.IsValid)
        {
            var hints = PlaceholderValueBinder.Describe(placeholder);
            throw new InvalidOperationException(string.Join("; ", binding.Errors.Append(hints)));
        }

        var key = RecipeComponentResolver.ValueKey(recipe.Id, capability, component, placeholder.Id);
        var stored = values.Save(
            key,
            placeholder,
            binding.Values[placeholder.Id],
            request.Update.ExpectedSha256);

        // A slot that forces this placeholder keeps both values aligned.
        var forced = resolution.Slot?.PlaceholderValues
            .SingleOrDefault(item => item.Id == placeholder.Id);
        if (forced is not null
            && !string.Equals(forced.Sha256, stored.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Slot '{resolution.Slot!.Id}' forces placeholder '{placeholder.Id}', so the recipe value must match the slot value.");
        }

        var updatedComponents = capability.Components
            .Select(item => item.ComponentId == component.ComponentId
                ? new RecipeComponent(
                    item.ComponentId,
                    item.Action,
                    item.BoundaryId,
                    item.SlotId,
                    item.LayerId,
                    item.ComponentTypeId,
                    item.Name,
                    item.PlaceholderValues
                        .Where(value => value.Id != placeholder.Id)
                        .Append(new PlaceholderValue(placeholder.Id, stored.Sha256))
                        .OrderBy(value => value.Id, StringComparer.Ordinal)
                        .ToArray())
                : item)
            .ToArray();
        var updatedCapabilities = recipe.Capabilities
            .Select(item => item.Module == capability.Module
                && item.CapabilityTypeId == capability.CapabilityTypeId
                && item.Id == capability.Id
                    ? new RecipeCapability(
                        item.Module,
                        item.Action,
                        item.Id,
                        item.CapabilityTypeId,
                        item.Name,
                        updatedComponents)
                    : item)
            .ToArray();
        recipes.Save(recipe.WithCapabilities(updatedCapabilities));

        return new RecipePlaceholderValueContent(
            placeholder.Id,
            format.Format(stored.Value, placeholder),
            stored.Sha256);
    }
}
