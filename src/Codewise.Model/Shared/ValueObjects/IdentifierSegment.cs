using System.Text.RegularExpressions;

namespace Codewise.Model.Shared;

/// <summary>
/// One Codewise model identifier. A valid identifier is lowercase kebab-case:
/// lowercase letters and digits separated by single hyphens (for example, <c>domain-entity</c>).
/// </summary>
public readonly record struct IdentifierSegment
{
    private static readonly Regex Pattern = new(
        "^[a-z][a-z0-9]*(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private IdentifierSegment(string value) => Value = value;

    public string Value { get; }

    public static IdentifierSegment Create(string? value, string parameterName, string? message = null) =>
        TryCreate(value, out var segment)
            ? segment
            : throw new ArgumentException(
                message ?? "Value must be a lowercase kebab-case identifier (for example, domain-entity).",
                parameterName);

    public static bool TryCreate(string? value, out IdentifierSegment segment)
    {
        if (!IsValid(value))
        {
            segment = default;
            return false;
        }

        segment = new IdentifierSegment(value!);
        return true;
    }

    public override string ToString() => Value;

    private static bool IsValid(string? value) =>
        !string.IsNullOrEmpty(value) && Pattern.IsMatch(value);
}
