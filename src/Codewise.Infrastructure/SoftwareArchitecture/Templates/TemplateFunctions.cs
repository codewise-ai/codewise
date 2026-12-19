using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Scriban.Runtime;

namespace Codewise.Infrastructure.SoftwareArchitecture;

/// <summary>
/// Safe helpers exposed to templates as <c>cw.*</c>. Structured values are data, not code:
/// a value that is interpolated into generated source must be escaped for the target syntax.
/// </summary>
internal static class TemplateFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static ScriptObject Create()
    {
        var functions = new ScriptObject();
        functions.Import("identifier", new Func<string?, string>(Identifier));
        functions.Import("pascal_case", new Func<string?, string>(PascalCase));
        functions.Import("camel_case", new Func<string?, string>(CamelCase));
        functions.Import("snake_case", new Func<string?, string>(SnakeCase));
        functions.Import("kebab_case", new Func<string?, string>(KebabCase));
        functions.Import("remove_suffix", new Func<string?, string, string>(RemoveSuffix));
        functions.Import("stringLiteral", new Func<string?, string>(StringLiteral));
        functions.Import("json", new Func<object?, string>(Json));
        return functions;
    }

    /// <summary>Converts a component id to PascalCase: <c>domain-entity</c> → <c>DomainEntity</c>.</summary>
    private static string PascalCase(string? value) =>
        string.Concat(Words(value).Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    /// <summary>Converts a component id to camelCase: <c>domain-entity</c> → <c>domainEntity</c>.</summary>
    private static string CamelCase(string? value)
    {
        var words = Words(value).ToArray();
        return words.Length == 0
            ? string.Empty
            : words[0].ToLowerInvariant()
              + string.Concat(words.Skip(1).Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
    }

    /// <summary>Converts a component id to snake_case: <c>domain-entity</c> → <c>domain_entity</c>.</summary>
    private static string SnakeCase(string? value) =>
        string.Join('_', Words(value).Select(word => word.ToLowerInvariant()));

    /// <summary>Converts a component id to kebab-case: <c>DomainEntity</c> → <c>domain-entity</c>.</summary>
    private static string KebabCase(string? value) =>
        string.Join('-', Words(value).Select(word => word.ToLowerInvariant()));

    /// <summary>Removes an exact suffix, if present: <c>layer-kind</c> → <c>layer</c>.</summary>
    private static string RemoveSuffix(string? value, string suffix) =>
        value is not null
        && suffix.Length > 0
        && value.EndsWith(suffix, StringComparison.Ordinal)
            ? value[..^suffix.Length]
            : value ?? string.Empty;

    /// <summary>
    /// Splits on separators and camel-case boundaries so snake_case, kebab-case, camelCase,
    /// and PascalCase names can be converted to the same target convention.
    /// </summary>
    private static IEnumerable<string> Words(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            yield break;
        }

        var normalized = Regex.Replace(value, "[^A-Za-z0-9]+", " ").Trim();
        foreach (var chunk in normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var start = 0;
            for (var index = 1; index < chunk.Length; index++)
            {
                if (!char.IsUpper(chunk[index]))
                {
                    continue;
                }

                var previous = chunk[index - 1];
                var nextIsLower = index + 1 < chunk.Length && char.IsLower(chunk[index + 1]);
                if (char.IsLower(previous)
                    || char.IsDigit(previous)
                    || (char.IsUpper(previous) && nextIsLower))
                {
                    yield return chunk[start..index];
                    start = index;
                }
            }

            yield return chunk[start..];
        }
    }

    private static string Identifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "_";
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character) || character == '_')
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 && builder[^1] != '_')
            {
                builder.Append('_');
            }
        }

        if (builder.Length == 0)
        {
            return "_";
        }

        if (!char.IsLetter(builder[0]) && builder[0] != '_')
        {
            builder.Insert(0, '_');
        }

        return builder.ToString();
    }

    private static string StringLiteral(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length + 8);
        foreach (var character in value)
        {
            switch (character)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                case '\0':
                    builder.Append("\\0");
                    break;
                default:
                    if (char.IsControl(character))
                    {
                        builder.Append("\\u").Append(
                            ((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        return builder.ToString();
    }

    private static string Json(object? value) =>
        JsonSerializer.Serialize(Normalize(value), JsonOptions);

    private static object? Normalize(object? value) => value switch
    {
        null => null,
        ScriptObject scriptObject => scriptObject.ToDictionary(
            pair => pair.Key, pair => Normalize(pair.Value), StringComparer.Ordinal),
        string => value,
        System.Collections.IDictionary dictionary => dictionary.Keys.Cast<object>().ToDictionary(
            key => key.ToString() ?? string.Empty,
            key => Normalize(dictionary[key]),
            StringComparer.Ordinal),
        System.Collections.IEnumerable enumerable => enumerable.Cast<object?>().Select(Normalize).ToList(),
        _ => value
    };
}
