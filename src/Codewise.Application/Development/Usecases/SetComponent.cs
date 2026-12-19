
namespace Codewise.Application.Development.Usecases;

public sealed record SetComponentRequest(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId,
    string Name,
    string BoundaryBindingId,
    string SourcePath,
    IReadOnlyDictionary<string, string> PlaceholderValues);

public sealed record SetComponentResult(bool Created, string Kind, string Id);

/// <summary>Creates or updates a component and persists its placeholder values.</summary>
public sealed class SetComponent(
    IModuleRepository modules,
    IProjectSourceFileReader projectFiles,
    IComponentTemplateRenderer templates,
    IPlaceholderValueFormat format,
    IPlaceholderValueStore store,
    PlaceholderValueBinder binder)
{
    public SetComponentResult Execute(SetComponentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var module = modules.LoadModule(request.ModuleId);
        var hierarchy = module.GetComponentTypeHierarchy(request.LayerId, request.ComponentTypeId);
        var componentType = hierarchy[0];
        var declared = componentType.EffectivePlaceholders(hierarchy);
        var binding = Bind(format, binder, declared, request.PlaceholderValues);

        var rendered = templates.RenderComponentTemplate(
            request.ModuleId,
            request.LayerId,
            request.ComponentTypeId,
            request.ComponentId,
            request.Name,
            binding.Values,
            allowExistingFile: true,
            boundaryBindingId: request.BoundaryBindingId);
        if (!rendered.IsValid)
        {
            throw new InvalidOperationException(
                $"Component template validation failed: {string.Join("; ", rendered.Errors)}");
        }

        var renderedPath = rendered.RelativePath
            ?? throw new InvalidOperationException(
                "The template renderer returned no relative source path for a valid result.");
        var renderedContent = rendered.Content;
        if (!projectFiles.Exists(request.SourcePath))
        {
            throw new FileNotFoundException(
                "The source file must exist before the component is created or updated.",
                request.SourcePath);
        }

        var pathComparison = projectFiles.PathComparisonIsCaseSensitive
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;
        ValidateTemplatePath(request.SourcePath, renderedPath, pathComparison);
        var source = projectFiles.Read(request.SourcePath);
        if (componentType.RequiresTemplate)
        {
            ValidateTemplateContent(
                source.Content,
                renderedContent ?? throw new InvalidOperationException(
                    "The component type requires a content template but none was rendered."));
        }
        CapabilityPlaceholderConstraints.ValidateExistingBindings(
            module,
            request.LayerId,
            request.ComponentTypeId,
            request.ComponentId,
            declared,
            binding.Values,
            store);
        var created = module.WriteComponent(
            request.LayerId,
            request.ComponentTypeId,
            request.ComponentId,
            request.Name,
            request.BoundaryBindingId,
            new SourceFile(request.SourcePath, source.Sha256));
        var component = module.FindComponent(
            request.LayerId, request.ComponentTypeId, request.ComponentId);

        // Validate the module before touching placeholder files so an invalid component cannot
        // leave orphaned value files behind when persistence later rejects the model.
        module.Validate();
        SaveValues(component, store, module, request, declared, binding);
        modules.Save(module);
        return new SetComponentResult(created, "Component", request.ComponentId);
    }

    private static PlaceholderBinding Bind(
        IPlaceholderValueFormat format,
        PlaceholderValueBinder binder,
        IReadOnlyList<ComponentPlaceholder> declared,
        IReadOnlyDictionary<string, string> rawValues)
    {
        var parsed = new Dictionary<string, object?>(StringComparer.Ordinal);
        var errors = new List<string>();
        var declaredIds = declared.Select(placeholder => placeholder.Id).ToHashSet(StringComparer.Ordinal);
        var missing = declaredIds.Where(id => !rawValues.ContainsKey(id)).ToArray();
        var undeclared = rawValues.Keys.Where(id => !declaredIds.Contains(id)).ToArray();
        if (missing.Length > 0 || undeclared.Length > 0)
        {
            if (missing.Length > 0)
            {
                errors.Add($"Missing placeholder values: {string.Join(", ", missing)}.");
            }

            if (undeclared.Length > 0)
            {
                errors.Add($"Unused values for undeclared placeholders: {string.Join(", ", undeclared)}.");
            }

            throw new InvalidOperationException(string.Join("; ", errors));
        }

        foreach (var (placeholderId, raw) in rawValues)
        {
            if (!TryParse(format, raw, $"placeholders[\"{placeholderId}\"]", out var value, out var valueErrors))
            {
                errors.AddRange(valueErrors);
                continue;
            }

            parsed[placeholderId] = value;
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        var binding = binder.Bind(declared, parsed);
        if (binding.IsValid)
        {
            return binding;
        }

        var hints = declared
            .Where(placeholder => binding.Errors.Any(error => error.StartsWith(
                $"placeholders[\"{placeholder.Id}\"]", StringComparison.Ordinal)))
            .Select(PlaceholderValueBinder.Describe);
        throw new InvalidOperationException(string.Join("; ", binding.Errors.Concat(hints)));
    }

    private static void SaveValues(
        Component component,
        IPlaceholderValueStore store,
        Module module,
        SetComponentRequest request,
        IReadOnlyList<ComponentPlaceholder> declared,
        PlaceholderBinding binding)
    {
        var componentKey = ComponentKey.Create(
            request.ModuleId, request.LayerId, request.ComponentTypeId, request.ComponentId);
        var componentType = module.GetComponentTypeKey(request.LayerId, request.ComponentTypeId);
        var existing = component.PlaceholderValues.ToDictionary(value => value.Id, StringComparer.Ordinal);
        foreach (var placeholder in declared)
        {
            if (!binding.Values.TryGetValue(placeholder.Id, out var value))
            {
                continue;
            }

            var key = PlaceholderValueKey.Create(componentKey, componentType, placeholder.Id);
            var expectedSha256 = existing.TryGetValue(placeholder.Id, out var tracked)
                ? tracked.Sha256
                : null;
            var asset = store.Save(key, placeholder, value, expectedSha256);
            component.SetPlaceholderValue(new PlaceholderValue(placeholder.Id, asset.Sha256));
        }

        foreach (var staleId in existing.Keys
                     .Where(id => !binding.Values.ContainsKey(id))
                     .ToArray())
        {
            component.RemovePlaceholderValue(staleId);
        }
    }

    private static bool TryParse(
        IPlaceholderValueFormat format,
        string raw,
        string path,
        out object? value,
        out IReadOnlyList<string> errors) =>
        format.TryParse(raw, path, out value, out errors);

    private static void ValidateTemplatePath(
        string suppliedPath, string renderedPath, StringComparison comparison)
    {
        if (!string.Equals(suppliedPath.Replace('\\', '/'), renderedPath, comparison))
        {
            throw new InvalidOperationException(
                $"Source path '{suppliedPath}' does not match the rendered template path '{renderedPath}'.");
        }
    }

    private static void ValidateTemplateContent(string actualContent, string renderedContent)
    {
        if (!string.Equals(actualContent, renderedContent, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Source file content does not match the component type's rendered content template.");
        }
    }
}
