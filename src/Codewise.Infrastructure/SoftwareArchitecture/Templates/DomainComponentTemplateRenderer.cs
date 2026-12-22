using System.Globalization;
using System.Text.RegularExpressions;
using Codewise.Application;
using Codewise.Model.BoundaryCatalog;
using Scriban;
using Scriban.Runtime;

namespace Codewise.Infrastructure.SoftwareArchitecture;

public sealed class DomainComponentTemplateRenderer(
    IModuleRepository modules,
    IBoundaryCatalogRepository boundaries,
    IComponentTypeTemplateStore templates,
    IProjectSourceFileReader projectFiles) : IComponentTemplateRenderer
{
    public TemplateRenderResult RenderComponentTemplate(
        string moduleId,
        string layerId,
        string componentTypeId,
        string componentId,
        string componentName,
        IReadOnlyDictionary<string, object?> placeholderValues,
        bool allowExistingFile = false,
        string? boundaryBindingId = null)
    {
        ArgumentNullException.ThrowIfNull(placeholderValues);
        var module = modules.LoadModule(moduleId);
        var layer = module.FindLayer(layerId);
        var componentType = layer.FindComponentType(componentTypeId);
        var safeComponentId = IdentifierSegment.Create(
            componentId, nameof(componentId), $"'{componentId}' is not a safe path segment.").Value;

        var resolvedBindingId = boundaryBindingId;
        if (string.IsNullOrWhiteSpace(resolvedBindingId))
        {
            resolvedBindingId = module.Layers
                .SelectMany(item => item.ComponentTypes)
                .SelectMany(item => item.Components)
                .FirstOrDefault(item => string.Equals(item.Id, safeComponentId, StringComparison.Ordinal))
                ?.BoundaryBindingId;
        }

        var binding = string.IsNullOrWhiteSpace(resolvedBindingId)
            ? null
            : module.BoundaryBindings.FirstOrDefault(item =>
                string.Equals(item.Id, resolvedBindingId, StringComparison.Ordinal));
        var boundary = binding is not null
            ? new Boundary(binding.Id, binding.Name)
            : string.IsNullOrWhiteSpace(resolvedBindingId)
                ? null
                : boundaries.Read().Boundaries.FirstOrDefault(item =>
                    string.Equals(item.Id, resolvedBindingId, StringComparison.Ordinal));

        var hierarchy = module.GetComponentTypeHierarchy(layerId, componentTypeId);
        var declared = componentType.EffectivePlaceholders(hierarchy);
        var missing = declared.Where(item => !placeholderValues.ContainsKey(item.Id)).Select(item => item.Id).ToArray();
        var undeclared = placeholderValues.Keys.Except(declared.Select(item => item.Id), StringComparer.Ordinal).ToArray();
        if (missing.Length > 0 || undeclared.Length > 0)
        {
            var errors = new List<string>();
            if (missing.Length > 0) errors.Add($"Missing placeholder values: {string.Join(", ", missing)}.");
            if (undeclared.Length > 0) errors.Add($"Unused values for undeclared placeholders: {string.Join(", ", undeclared)}.");
            return TemplateRenderResult.Invalid(errors);
        }

        var context = CreateContext(
            module, layer, componentType, safeComponentId, componentName, placeholderValues, boundary);
        var contentTemplate = componentType.RequiresTemplate
            ? ReadContentTemplate(module, hierarchy)
            : templates.FindComponentTypeTemplate(
                hierarchy.Select(module.GetComponentTypeKey).ToArray());
        (string? Content, string? Error) renderedContent = (null, null);
        if (contentTemplate is not null)
        {
            renderedContent = Render(contentTemplate.Content, context, "source template");
            if (renderedContent.Error is not null)
            {
                return TemplateRenderResult.Invalid([renderedContent.Error]);
            }
        }

        var pathTemplate = componentType.EffectiveFilePathTemplate(hierarchy);
        if (string.IsNullOrWhiteSpace(pathTemplate))
        {
            return TemplateRenderResult.Invalid(["The component type and its base types do not define filePathTemplate."]);
        }
        var renderedPath = Render(pathTemplate, context, "filePathTemplate");
        if (renderedPath.Error is not null)
        {
            return TemplateRenderResult.Invalid([renderedPath.Error]);
        }
        if (string.IsNullOrWhiteSpace(renderedPath.Content) || Path.IsPathRooted(renderedPath.Content))
        {
            return TemplateRenderResult.Invalid(["The rendered source path must be a non-empty relative path."]);
        }

        var moduleRelativePath = renderedPath.Content.Replace('\\', '/');
        var effectivePath = module.RootPath.Combine(moduleRelativePath);
        string canonicalRelativePath;
        try
        {
            canonicalRelativePath = projectFiles.GetCanonicalRelativePath(effectivePath);
        }
        catch (ArgumentException exception)
        {
            return TemplateRenderResult.Invalid([exception.Message]);
        }
        catch (NotSupportedException exception)
        {
            return TemplateRenderResult.Invalid([$"The rendered source path is invalid: {exception.Message}"]);
        }
        catch (PathTooLongException exception)
        {
            return TemplateRenderResult.Invalid([$"The rendered source path is invalid: {exception.Message}"]);
        }

        if (!IsInsideModuleRoot(canonicalRelativePath, module, projectFiles.PathComparisonIsCaseSensitive))
        {
            return TemplateRenderResult.Invalid(
                [$"The rendered source path escapes the module root '{module.RootPath}'."]);
        }

        if (!allowExistingFile && projectFiles.Exists(canonicalRelativePath))
        {
            return TemplateRenderResult.Invalid(
                [$"The proposed source path already exists: {canonicalRelativePath}"]);
        }

        var unused = contentTemplate is null
            ? declared.Where(item => !IsPlaceholderReferenced(pathTemplate, item.Id))
                .Select(item => item.Id)
                .ToArray()
            : declared.Where(item => !IsPlaceholderReferenced(contentTemplate.Content, item.Id)
                && !IsPlaceholderReferenced(pathTemplate, item.Id))
                .Select(item => item.Id)
                .ToArray();
        return new TemplateRenderResult(
            true,
            renderedContent.Content,
            canonicalRelativePath,
            [],
            unused);
    }

    private SpecificationAsset ReadContentTemplate(Module module, IReadOnlyList<ComponentType> hierarchy) =>
        templates.FindComponentTypeTemplate(
            hierarchy.Select(module.GetComponentTypeKey).ToArray())
        ?? throw new SpecificationAssetNotFoundException(
            $"No content template exists for component type '{hierarchy[0].Id}' or its base types.");

    private static Dictionary<string, object?> CreateContext(
        Module module,
        Layer layer,
        ComponentType componentType,
        string componentId,
        string componentName,
        IReadOnlyDictionary<string, object?> placeholderValues,
        Boundary? boundary) => new(StringComparer.Ordinal)
        {
            ["componentId"] = componentId,
            ["componentName"] = componentName,
            ["moduleId"] = module.Id,
            ["moduleName"] = module.Name,
            ["layerId"] = layer.Id,
            ["layerName"] = layer.Name,
            ["componentTypeId"] = componentType.Id,
            ["componentTypeName"] = componentType.Name,
            ["boundaryId"] = boundary?.Id ?? string.Empty,
            ["boundaryName"] = boundary?.Name ?? string.Empty,
            ["moduleRoot"] = module.RootPath.Value,
            ["placeholders"] = ToScriptObject(placeholderValues)
        };

    /// <summary>
    /// A module root is a placement boundary: a component path template cannot climb out of it
    /// with <c>..</c> path segments or resolve elsewhere inside the workspace.
    /// </summary>
    private static bool IsInsideModuleRoot(string canonicalPath, Module module, bool caseSensitive)
    {
        if (module.RootPath.IsWorkspaceRoot)
        {
            return true;
        }

        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var normalizedPath = canonicalPath.Replace('\\', '/');
        return string.Equals(normalizedPath, module.RootPath.Value, comparison)
            || normalizedPath.StartsWith(module.RootPath.Value + "/", comparison);
    }

    private static ScriptObject ToScriptObject(IReadOnlyDictionary<string, object?> values)
    {
        var scriptObject = new ScriptObject();
        foreach (var pair in values)
        {
            scriptObject.Add(pair.Key, ToScriptValue(pair.Value));
        }

        return scriptObject;
    }

    private static object? ToScriptValue(object? value) => value switch
    {
        null => null,
        IReadOnlyDictionary<string, object?> map => ToScriptObject(map),
        string => value,
        System.Collections.IEnumerable sequence => sequence.Cast<object?>().Select(ToScriptValue).ToList(),
        _ => value
    };

    private static (string? Content, string? Error) Render(
        string source, IReadOnlyDictionary<string, object?> values, string label)
    {
        var template = Template.Parse(source);
        if (template.HasErrors)
        {
            return (null, $"Invalid {label}: {string.Join("; ", template.Messages.Select(message => message.Message))}");
        }
        try
        {
            var scriptObject = new ScriptObject();
            foreach (var pair in values) scriptObject.Add(pair.Key, pair.Value);
            scriptObject.Add("cw", TemplateFunctions.Create());
            var context = new TemplateContext { StrictVariables = true };
            context.PushGlobal(scriptObject);
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                return (ApplyLineEndings(template.Render(context), source), null);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }
        catch (Exception exception) when (exception is Scriban.Syntax.ScriptRuntimeException or InvalidOperationException)
        {
            return (null, $"Could not render {label}: {exception.Message}");
        }
    }

    /// <summary>
    /// Code generation follows the template's line-ending convention. YAML normalizes
    /// multiline values to LF, so a CRLF template still produces CRLF output.
    /// </summary>
    private static string ApplyLineEndings(string content, string template)
    {
        var newline = template.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var normalized = content.Replace("\r\n", "\n").Replace('\r', '\n');
        return newline == "\n" ? normalized : normalized.Replace("\n", "\r\n");
    }

    private static bool IsPlaceholderReferenced(string template, string placeholderId)    {
        var key = Regex.Escape(placeholderId);
        return Regex.IsMatch(template, $@"placeholders\s*\[\s*['""]{key}['""]\s*\]", RegexOptions.CultureInvariant)
            || Regex.IsMatch(template, $@"placeholders\.{key}(?![\w-])", RegexOptions.CultureInvariant);
    }

}
