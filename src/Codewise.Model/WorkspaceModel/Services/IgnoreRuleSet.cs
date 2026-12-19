using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>
/// A small gitignore-compatible rule set. Rules are evaluated against project-relative
/// paths; the last matching rule wins, and an ignored directory hides its descendants.
/// </summary>
public sealed class IgnoreRuleSet
{
    private readonly IReadOnlyList<IgnoreRule> _rules;

    private IgnoreRuleSet(IReadOnlyList<IgnoreRule> rules, IReadOnlyList<string> errors)
    {
        _rules = rules;
        Errors = errors;
        HasNegations = rules.Any(rule => rule.Negated);
    }

    public IReadOnlyList<string> Errors { get; }
    public bool HasNegations { get; }

    public static IgnoreRuleSet Empty { get; } = new([], []);

    public static IgnoreRuleSet Parse(string? content, bool caseSensitive)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new IgnoreRuleSet([], []);
        }

        var rules = new List<IgnoreRule>();
        var errors = new List<string>();
        var lineNumber = 0;
        foreach (var rawLine in content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            lineNumber++;
            var line = rawLine.TrimEnd();
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            if (line is "!" or "/")
            {
                errors.Add($"Line {lineNumber}: the pattern is empty.");
                continue;
            }

            var negated = line[0] == '!';
            var pattern = negated ? line[1..] : line;
            if (pattern.Length == 0)
            {
                errors.Add($"Line {lineNumber}: the pattern is empty.");
                continue;
            }

            var directoryOnly = pattern.EndsWith('/');
            if (directoryOnly)
            {
                pattern = pattern.TrimEnd('/');
            }

            if (pattern.Length == 0)
            {
                errors.Add($"Line {lineNumber}: the pattern is empty.");
                continue;
            }

            var anchored = pattern.StartsWith('/') || pattern.Contains('/');
            pattern = pattern.TrimStart('/');
            var globText = anchored ? pattern : $"**/{pattern}";
            try
            {
                rules.Add(new IgnoreRule(globText, negated, directoryOnly, GlobPattern.Parse(globText, caseSensitive)));
            }
            catch (ArgumentException exception)
            {
                errors.Add($"Line {lineNumber}: {exception.Message}");
            }
        }

        return new IgnoreRuleSet(rules, errors);
    }

    public bool IsIgnored(string relativePath, bool isDirectory)
    {
        var normalized = GlobPattern.Normalize(relativePath);
        if (normalized.Length == 0)
        {
            return false;
        }

        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (var length = 1; length < segments.Length; length++)
        {
            var ancestor = string.Join('/', segments.Take(length));
            if (Evaluate(ancestor, isDirectory: true))
            {
                // Git does not allow re-including a file whose parent directory is ignored.
                return true;
            }
        }

        return Evaluate(normalized, isDirectory);
    }

    private bool Evaluate(string candidate, bool isDirectory)
    {
        var ignored = false;
        foreach (var rule in _rules)
        {
            if (rule.DirectoryOnly && !isDirectory)
            {
                continue;
            }

            if (rule.Glob.IsMatch(candidate))
            {
                ignored = !rule.Negated;
            }
        }

        return ignored;
    }
}

internal sealed record IgnoreRule(string Pattern, bool Negated, bool DirectoryOnly, GlobPattern Glob);
