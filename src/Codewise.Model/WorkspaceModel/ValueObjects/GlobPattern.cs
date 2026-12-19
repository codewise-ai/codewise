using System.Text;
using System.Text.RegularExpressions;

using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>
/// Matches project-relative paths against a gitignore-style glob. Segments are separated
/// by '/', '*' and '?' never cross a segment boundary, and a '**' segment matches zero or
/// more directories.
/// </summary>
public sealed class GlobPattern
{
    private readonly string[] _segments;
    private readonly Regex[] _segmentMatchers;

    private GlobPattern(string pattern, string[] segments, Regex[] segmentMatchers)
    {
        Pattern = pattern;
        _segments = segments;
        _segmentMatchers = segmentMatchers;
        LiteralPrefixLength = CountLiteralPrefix(pattern);
    }

    public string Pattern { get; }

    /// <summary>Number of literal characters before the first wildcard.</summary>
    public int LiteralPrefixLength { get; }

    public static GlobPattern Parse(string pattern, bool caseSensitive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        var normalized = Normalize(pattern);
        if (normalized.Length == 0)
        {
            throw new ArgumentException("A glob pattern cannot be empty.", nameof(pattern));
        }

        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            throw new ArgumentException("A glob pattern cannot be empty.", nameof(pattern));
        }

        var matchers = segments
            .Select(segment => segment == "**" ? null : BuildSegmentMatcher(segment, caseSensitive))
            .Select(matcher => matcher!)
            .ToArray();
        return new GlobPattern(normalized, segments, matchers);
    }

    public bool IsMatch(string relativePath)
    {
        var normalized = Normalize(relativePath);
        if (normalized.Length == 0)
        {
            return false;
        }

        var pathSegments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return IsMatch(0, 0, pathSegments);
    }

    public static string Normalize(string path)
    {
        var normalized = (path ?? string.Empty).Replace('\\', '/').Trim();
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        normalized = normalized.Trim('/');
        return normalized;
    }

    private bool IsMatch(int patternIndex, int pathIndex, string[] pathSegments)
    {
        if (patternIndex == _segments.Length)
        {
            return pathIndex == pathSegments.Length;
        }

        if (_segments[patternIndex] == "**")
        {
            if (patternIndex == _segments.Length - 1)
            {
                // A trailing '/**' matches everything inside, not the directory itself.
                return pathIndex < pathSegments.Length;
            }

            for (var next = pathIndex; next <= pathSegments.Length; next++)
            {
                if (IsMatch(patternIndex + 1, next, pathSegments))
                {
                    return true;
                }
            }

            return false;
        }

        if (pathIndex >= pathSegments.Length)
        {
            return false;
        }

        return _segmentMatchers[patternIndex].IsMatch(pathSegments[pathIndex])
            && IsMatch(patternIndex + 1, pathIndex + 1, pathSegments);
    }

    private static Regex BuildSegmentMatcher(string segment, bool caseSensitive)
    {
        var builder = new StringBuilder("^");
        for (var index = 0; index < segment.Length; index++)
        {
            var character = segment[index];
            switch (character)
            {
                case '*':
                    builder.Append("[^/]*");
                    break;
                case '?':
                    builder.Append("[^/]");
                    break;
                case '[':
                    AppendCharacterClass(builder, segment, ref index);
                    break;
                case '\\' when index + 1 < segment.Length:
                    builder.Append(Regex.Escape(segment[++index].ToString()));
                    break;
                default:
                    builder.Append(Regex.Escape(character.ToString()));
                    break;
            }
        }

        builder.Append('$');
        var options = RegexOptions.CultureInvariant | RegexOptions.Singleline;
        if (!caseSensitive)
        {
            options |= RegexOptions.IgnoreCase;
        }

        return new Regex(builder.ToString(), options);
    }

    private static void AppendCharacterClass(StringBuilder builder, string segment, ref int index)
    {
        var close = segment.IndexOf(']', index + 1);
        if (close < 0)
        {
            builder.Append("\\[");
            return;
        }

        var content = segment[(index + 1)..close];
        if (content.Length == 0)
        {
            builder.Append("\\[\\]");
            index = close;
            return;
        }

        builder.Append('[');
        if (content[0] is '!' or '^')
        {
            builder.Append('^');
            content = content[1..];
        }

        foreach (var character in content)
        {
            if (character is '\\' or ']' or '^')
            {
                builder.Append('\\');
            }

            builder.Append(character);
        }

        builder.Append(']');
        index = close;
    }

    private static int CountLiteralPrefix(string pattern)
    {
        var length = 0;
        foreach (var character in pattern)
        {
            if (character is '*' or '?' or '[')
            {
                break;
            }

            length++;
        }

        return length;
    }
}
