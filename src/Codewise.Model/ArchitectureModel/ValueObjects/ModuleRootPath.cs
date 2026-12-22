namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// The workspace-relative folder a module's architecture paths are placed under.
/// <c>"."</c> is the workspace root, which keeps architecture path templates
/// workspace-relative by default.
/// </summary>
public sealed record ModuleRootPath
{
    public const string WorkspaceRoot = ".";
    public static readonly ModuleRootPath Default = new(WorkspaceRoot);

    private ModuleRootPath(string value) => Value = value;

    public string Value { get; }

    public bool IsWorkspaceRoot => string.Equals(Value, WorkspaceRoot, StringComparison.Ordinal);

    public static ModuleRootPath Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Default;
        }

        var normalized = value.Trim().Replace('\\', '/');
        if (normalized.StartsWith('/')
            || (normalized.Length >= 2 && char.IsLetter(normalized[0]) && normalized[1] == ':'))
        {
            throw new ArgumentException(
                "The module root path must be relative to the workspace.",
                nameof(value));
        }

        var segments = new List<string>();
        foreach (var segment in normalized.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                throw new ArgumentException(
                    "The module root path cannot escape the workspace.",
                    nameof(value));
            }

            if (segment.Any(character =>
                    char.IsControl(character)
                    || character is ':' or '*' or '?' or '[' or ']'))
            {
                throw new ArgumentException(
                    "The module root path contains an invalid character.",
                    nameof(value));
            }

            segments.Add(segment);
        }

        return segments.Count == 0
            ? Default
            : new ModuleRootPath(string.Join('/', segments));
    }

    public string Combine(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        var normalized = relativePath.Replace('\\', '/');
        return IsWorkspaceRoot ? normalized : $"{Value}/{normalized}";
    }

    public override string ToString() => Value;
}
