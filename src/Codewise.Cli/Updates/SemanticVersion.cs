using System.Globalization;

namespace Codewise.Cli.Updates;

/// <summary>
/// A SemVer 2.0 version: MAJOR.MINOR.PATCH[-PRERELEASE][+BUILD]. Build metadata is ignored in
/// comparisons; prerelease identifiers follow the SemVer numeric/alphanumeric precedence rules.
/// </summary>
public sealed class SemanticVersion : IComparable<SemanticVersion>, IEquatable<SemanticVersion>
{
    private SemanticVersion(int major, int minor, int patch, string prerelease, string build)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        Prerelease = prerelease;
        Build = build;
    }

    public int Major { get; }
    public int Minor { get; }
    public int Patch { get; }
    public string Prerelease { get; }
    public string Build { get; }
    public bool IsPrerelease => Prerelease.Length > 0;

    public static SemanticVersion Parse(string value)
    {
        if (!TryParse(value, out var version))
        {
            throw new ArgumentException($"'{value}' is not a valid semantic version.", nameof(value));
        }

        return version!;
    }

    public static bool TryParse(string? value, out SemanticVersion? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();
        if (text.StartsWith('v') || text.StartsWith('V'))
        {
            text = text[1..];
        }

        var buildIndex = text.IndexOf('+');
        var build = buildIndex >= 0 ? text[(buildIndex + 1)..] : string.Empty;
        var mainAndPre = buildIndex >= 0 ? text[..buildIndex] : text;
        if (buildIndex >= 0 && !AreIdentifiersValid(build, allowLeadingZeroes: true))
        {
            return false;
        }

        var prereleaseIndex = mainAndPre.IndexOf('-');
        var prerelease = prereleaseIndex >= 0 ? mainAndPre[(prereleaseIndex + 1)..] : string.Empty;
        var core = prereleaseIndex >= 0 ? mainAndPre[..prereleaseIndex] : mainAndPre;
        if (prereleaseIndex >= 0 && !AreIdentifiersValid(prerelease, allowLeadingZeroes: false))
        {
            return false;
        }

        var parts = core.Split('.');
        if (parts.Length != 3
            || !TryParseNumber(parts[0], out var major)
            || !TryParseNumber(parts[1], out var minor)
            || !TryParseNumber(parts[2], out var patch))
        {
            return false;
        }

        version = new SemanticVersion(major, minor, patch, prerelease, build);
        return true;
    }

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        var result = Major.CompareTo(other.Major);
        if (result != 0) return result;
        result = Minor.CompareTo(other.Minor);
        if (result != 0) return result;
        result = Patch.CompareTo(other.Patch);
        if (result != 0) return result;

        if (IsPrerelease != other.IsPrerelease)
        {
            return IsPrerelease ? -1 : 1;
        }

        if (!IsPrerelease)
        {
            return 0;
        }

        var left = Prerelease.Split('.');
        var right = other.Prerelease.Split('.');
        var count = Math.Min(left.Length, right.Length);
        for (var index = 0; index < count; index++)
        {
            var leftIdentifier = left[index];
            var rightIdentifier = right[index];
            var leftIsNumeric = IsNumeric(leftIdentifier);
            var rightIsNumeric = IsNumeric(rightIdentifier);
            if (leftIsNumeric && rightIsNumeric)
            {
                result = ParseNumeric(leftIdentifier).CompareTo(ParseNumeric(rightIdentifier));
            }
            else if (leftIsNumeric != rightIsNumeric)
            {
                result = leftIsNumeric ? -1 : 1;
            }
            else
            {
                result = string.CompareOrdinal(leftIdentifier, rightIdentifier);
            }

            if (result != 0)
            {
                return result;
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    public bool Equals(SemanticVersion? other) => other is not null && CompareTo(other) == 0;

    public override bool Equals(object? obj) => Equals(obj as SemanticVersion);

    public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, Prerelease);

    public override string ToString()
    {
        var text = $"{Major}.{Minor}.{Patch}";
        if (IsPrerelease)
        {
            text += "-" + Prerelease;
        }

        if (Build.Length > 0)
        {
            text += "+" + Build;
        }

        return text;
    }

    /// <summary>Returns the version part of an informational version (drops build metadata).</summary>
    public static SemanticVersion ParseFromInformational(string informationalVersion)
    {
        var plus = informationalVersion.IndexOf('+');
        var value = plus >= 0 ? informationalVersion[..plus] : informationalVersion;
        return Parse(value);
    }

    private static bool TryParseNumber(string text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value)
        && !(text.Length > 1 && text[0] == '0');

    private static bool IsNumeric(string identifier) =>
        identifier.Length > 0 && identifier.All(character => character is >= '0' and <= '9');

    private static int ParseNumeric(string identifier) =>
        int.Parse(identifier, NumberStyles.None, CultureInfo.InvariantCulture);

    private static bool AreIdentifiersValid(string value, bool allowLeadingZeroes)
    {
        if (value.Length == 0)
        {
            return false;
        }

        foreach (var identifier in value.Split('.'))
        {
            if (identifier.Length == 0)
            {
                return false;
            }

            foreach (var character in identifier)
            {
                if (!(character is >= '0' and <= '9' or >= 'a' and <= 'z' or >= 'A' and <= 'Z' or '-'))
                {
                    return false;
                }
            }

            if (!allowLeadingZeroes && identifier.Length > 1 && identifier[0] == '0' && IsNumeric(identifier))
            {
                return false;
            }
        }

        return true;
    }
}
