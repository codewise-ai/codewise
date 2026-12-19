
namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record PreviewComponentRequest(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId,
    string ComponentName,
    IReadOnlyDictionary<string, string> PlaceholderValues,
    bool AllowExistingFile = false,
    string? BoundaryBindingId = null);

/// <summary>Renders the effective component templates without writing a source file.</summary>
public sealed class PreviewComponent(
    IModuleRepository modules,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder,
    IComponentTemplateRenderer renderer)
{
    public TemplateRenderResult Execute(PreviewComponentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var module = modules.LoadModule(request.ModuleId);
        var hierarchy = module.GetComponentTypeHierarchy(request.LayerId, request.ComponentTypeId);
        var declared = hierarchy[0].EffectivePlaceholders(hierarchy);

        var parsed = new Dictionary<string, object?>(StringComparer.Ordinal);
        var errors = new List<string>();
        foreach (var (placeholderId, raw) in request.PlaceholderValues)
        {
            if (!TryParse(format, raw, $"placeholders[\"{placeholderId}\"]", out var value, out var valueErrors))
            {
                errors.AddRange(valueErrors);
                continue;
            }

            parsed[placeholderId] = value;
        }

        var declaredIds = declared.Select(placeholder => placeholder.Id).ToHashSet(StringComparer.Ordinal);
        var missing = declaredIds.Where(id => !request.PlaceholderValues.ContainsKey(id)).ToArray();
        var undeclared = request.PlaceholderValues.Keys
            .Where(id => !declaredIds.Contains(id)).ToArray();
        if (missing.Length > 0 || undeclared.Length > 0)
        {
            var shapeErrors = new List<string>();
            if (missing.Length > 0)
            {
                shapeErrors.Add($"Missing placeholder values: {string.Join(", ", missing)}.");
            }

            if (undeclared.Length > 0)
            {
                shapeErrors.Add($"Unused values for undeclared placeholders: {string.Join(", ", undeclared)}.");
            }

            return TemplateRenderResult.Invalid(shapeErrors);
        }

        if (errors.Count > 0)
        {
            return TemplateRenderResult.Invalid(errors);
        }

        var binding = binder.Bind(declared, parsed);
        if (!binding.IsValid)
        {
            var hints = declared
                .Where(placeholder => binding.Errors.Any(error => error.StartsWith(
                    $"placeholders[\"{placeholder.Id}\"]", StringComparison.Ordinal)))
                .Select(PlaceholderValueBinder.Describe);
            return TemplateRenderResult.Invalid(binding.Errors.Concat(hints).ToArray());
        }

        return renderer.RenderComponentTemplate(
            request.ModuleId,
            request.LayerId,
            request.ComponentTypeId,
            request.ComponentId,
            request.ComponentName,
            binding.Values,
            request.AllowExistingFile,
            request.BoundaryBindingId);
    }

    private static bool TryParse(
        IPlaceholderValueFormat format,
        string raw,
        string path,
        out object? value,
        out IReadOnlyList<string> errors) =>
        format.TryParse(raw, path, out value, out errors);
}
