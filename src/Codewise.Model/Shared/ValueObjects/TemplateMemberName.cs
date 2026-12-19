using System.Text.RegularExpressions;

namespace Codewise.Model.Shared;

/// <summary>
/// A name that can be used as a member in a component template, such as a placeholder
/// field: lowercase kebab-case letters and digits separated by single hyphens.
/// </summary>
public readonly record struct TemplateMemberName
{
    private static readonly Regex Pattern =
        new("^[a-z][a-z0-9]*(?:-[a-z0-9]+)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private TemplateMemberName(string value) => Value = value;

    public string Value { get; }

    public static TemplateMemberName Create(string? value, string parameterName, string? message = null) =>
        TryCreate(value, out var memberName)
            ? memberName
            : throw new ArgumentException(
                message
                ?? "Value must be a lowercase kebab-case identifier (for example, domain-entity).",
                parameterName);

    public static bool TryCreate(string? value, out TemplateMemberName memberName)
    {
        if (value is null || !Pattern.IsMatch(value))
        {
            memberName = default;
            return false;
        }

        memberName = new TemplateMemberName(value);
        return true;
    }

    public override string ToString() => Value;
}
