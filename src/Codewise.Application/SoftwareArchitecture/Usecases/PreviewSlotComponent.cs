using Codewise.Application.Shared.Ports;
using Codewise.Application.SoftwareArchitecture.Contracts;
using Codewise.Model.ArchitectureModel;

namespace Codewise.Application.SoftwareArchitecture.Usecases;

public sealed record PreviewSlotComponentRequest(
    string ArchitectureId,
    string LayerId,
    string ComponentTypeId,
    string? ModuleId,
    string? ComponentId,
    string? ComponentName,
    IReadOnlyDictionary<string, string>? PlaceholderValues,
    string? BoundaryBindingId = null);

/// <summary>
/// Renders a component type's effective templates for a capability slot preview. Only the
/// placeholders forced by the slot are parsed and validated; every other declared placeholder is
/// replaced with a visible marker so the preview shows both the rendered output and the values
/// the component must still supply when the capability is created.
/// </summary>
public sealed class PreviewSlotComponent(
    IModuleRepository modules,
    IPlaceholderValueFormat format,
    PlaceholderValueBinder binder,
    IComponentTemplateRenderer renderer)
{
    public ComponentPreviewResult Execute(PreviewSlotComponentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var module = modules.LoadModule(
            string.IsNullOrWhiteSpace(request.ModuleId) ? request.ArchitectureId : request.ModuleId);
        var hierarchy = module.GetComponentTypeHierarchy(request.LayerId, request.ComponentTypeId);
        var componentType = hierarchy[0];
        var declared = componentType.EffectivePlaceholders(hierarchy);
        var declaredById = declared.ToDictionary(placeholder => placeholder.Id, StringComparer.Ordinal);
        var rawValues = request.PlaceholderValues
            ?? new Dictionary<string, string>(StringComparer.Ordinal);

        var errors = new List<string>();
        var undeclared = rawValues.Keys
            .Where(id => !declaredById.ContainsKey(id))
            .ToArray();
        if (undeclared.Length > 0)
        {
            errors.Add($"Unused values for undeclared placeholders: {string.Join(", ", undeclared)}.");
        }

        var provided = declared
            .Where(placeholder => rawValues.ContainsKey(placeholder.Id))
            .ToArray();
        var parsed = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var placeholder in provided)
        {
            var path = $"placeholders[\"{placeholder.Id}\"]";
            if (!format.TryParse(
                    rawValues[placeholder.Id] ?? string.Empty,
                    path,
                    out var parsedValue,
                    out var parseErrors)
                || parseErrors.Count > 0)
            {
                errors.AddRange(parseErrors);
                continue;
            }

            parsed[placeholder.Id] = parsedValue;
        }

        var unforced = declared
            .Where(placeholder => !rawValues.ContainsKey(placeholder.Id))
            .Select(PlaceholderDeclarationMapper.ToDeclaration)
            .ToArray();
        if (errors.Count > 0)
        {
            return new ComponentPreviewResult(false, null, null, errors, [], unforced);
        }

        var binding = binder.Bind(provided, parsed);
        if (!binding.IsValid)
        {
            var hints = provided
                .Where(placeholder => binding.Errors.Any(error => error.StartsWith(
                    $"placeholders[\"{placeholder.Id}\"]", StringComparison.Ordinal)))
                .Select(PlaceholderValueBinder.Describe);
            return new ComponentPreviewResult(
                false, null, null, binding.Errors.Concat(hints).ToArray(), [], unforced);
        }

        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var placeholder in declared)
        {
            values[placeholder.Id] = binding.Values.TryGetValue(placeholder.Id, out var forced)
                ? forced
                : CreateMarker(placeholder, placeholder.Id);
        }

        var rendered = renderer.RenderComponentTemplate(
            module.Id,
            request.LayerId,
            request.ComponentTypeId,
            string.IsNullOrWhiteSpace(request.ComponentId) ? "preview" : request.ComponentId,
            string.IsNullOrWhiteSpace(request.ComponentName) ? "Preview" : request.ComponentName,
            values,
            allowExistingFile: true,
            boundaryBindingId: request.BoundaryBindingId);

        return new ComponentPreviewResult(
            rendered.IsValid,
            rendered.Content,
            rendered.RelativePath,
            rendered.Errors,
            rendered.UnusedPlaceholders,
            unforced);
    }

    private static object? CreateMarker(ComponentPlaceholder placeholder, string path) =>
        placeholder.Many
            ? new List<object?> { CreateMarkerSingle(placeholder, path) }
            : CreateMarkerSingle(placeholder, path);

    private static object? CreateMarkerSingle(ComponentPlaceholder placeholder, string path) =>
        placeholder.Kind == PlaceholderValueKind.Record
            ? (placeholder.Fields ?? []).ToDictionary(
                field => field.Id,
                field => CreateFieldMarker(field, $"{path}.{field.Id}"),
                StringComparer.Ordinal)
            : $"«{path}»";

    private static object? CreateFieldMarker(PlaceholderField field, string path) =>
        field.Many
            ? new List<object?> { CreateFieldMarkerSingle(field, path) }
            : CreateFieldMarkerSingle(field, path);

    private static object? CreateFieldMarkerSingle(PlaceholderField field, string path) =>
        field.Kind == PlaceholderValueKind.Record
            ? (field.Fields ?? []).ToDictionary(
                nested => nested.Id,
                nested => CreateFieldMarker(nested, $"{path}.{nested.Id}"),
                StringComparer.Ordinal)
            : $"«{path}»";
}
