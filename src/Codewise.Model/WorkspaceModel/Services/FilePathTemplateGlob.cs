using System.Text.RegularExpressions;

using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>
/// Turns a component type's filePathTemplate into the path glob that describes which
/// files the type expects to control. Scriban placeholders become single-segment
/// wildcards, so 'src/{{ componentId }}.cs' becomes 'src/*.cs'.
/// </summary>
public static class FilePathTemplateGlob
{
    private static readonly Regex Placeholder = new(@"\{\{[^}]*\}\}", RegexOptions.Compiled);

    public static string? ToGlob(string? filePathTemplate, string? moduleRootPath = null)
    {
        if (string.IsNullOrWhiteSpace(filePathTemplate))
        {
            return null;
        }

        var normalized = filePathTemplate.Replace('\\', '/').Trim();
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        normalized = normalized.TrimStart('/');
        if (normalized.Length == 0)
        {
            return null;
        }

        var templateGlob = Placeholder.Replace(normalized, "*");
        var root = ModuleRootPath.Create(moduleRootPath);
        if (root.IsWorkspaceRoot)
        {
            return templateGlob;
        }

        return $"{root.Value}/{templateGlob}";
    }
}
