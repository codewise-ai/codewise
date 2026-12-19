using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;


namespace Codewise.Application.Tests;

/// <summary>
/// Test adapter: reads and writes placeholder values as canonical YAML. The host
/// wires the JSON adapter; this helper keeps the binder tests written against YAML
/// fixtures. Syntax is parsed into the neutral value graph the binder validates.
/// </summary>
public sealed class YamlPlaceholderValueFormat : IPlaceholderValueFormat
{
    private static readonly Regex NumberPattern = new(
        @"^[+-]?(\d+(\.\d*)?|\.\d+)([eE][+-]?\d+)?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex DatePattern = new(
        @"^\d{4}-\d{2}-\d{2}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex TimePattern = new(
        @"^\d{1,2}:\d{2}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private const string PlainIndicators = "-?:,[]{}#&*!|>'\"%@`";

    public bool TryParse(
        string raw,
        string path,
        out object? value,
        out IReadOnlyList<string> errors)
    {
        var messages = new List<string>();
        value = null;
        var document = Load(raw, path, messages);
        if (document is null)
        {
            errors = messages;
            return false;
        }

        if (!HasUniqueNodes(document))
        {
            messages.Add($"{path}: YAML aliases are not supported.");
            errors = messages;
            return false;
        }

        value = ConvertNode(document, path, messages);
        errors = messages;
        return messages.Count == 0;
    }

    /// <summary>Serializes a typed value as canonical YAML: two-space indents and literal blocks.</summary>
    public string Format(object? value, ComponentPlaceholder placeholder)
    {
        var builder = new StringBuilder();
        WriteRoot(builder, value, placeholder.Kind, placeholder.Many, placeholder.Fields ?? []);
        if (builder.Length == 0 || builder[^1] != '\n')
        {
            builder.Append('\n');
        }

        return builder.ToString();
    }

    private static YamlNode? Load(string raw, string path, List<string> errors)
    {
        raw = raw.TrimStart('\uFEFF');
        if (string.IsNullOrWhiteSpace(raw))
        {
            // An empty submission is not a syntax error: the domain decides what an empty raw
            // scalar means for each declared shape. Quoted-empty ("") is the neutral form.
            return new YamlScalarNode(string.Empty) { Style = ScalarStyle.DoubleQuoted };
        }

        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(raw));
            if (stream.Documents.Count == 0)
            {
                // A comment-only submission carries no node; the domain decides its meaning.
                return new YamlScalarNode(string.Empty) { Style = ScalarStyle.DoubleQuoted };
            }

            if (stream.Documents.Count > 1)
            {
                errors.Add($"{path}: expected exactly one YAML document.");
                return null;
            }

            return stream.Documents[0].RootNode;
        }
        catch (YamlException exception)
        {
            errors.Add($"{path}: invalid YAML. {exception.Message}");
            return null;
        }
        catch (ArgumentException exception)
        {
            errors.Add($"{path}: invalid YAML. {exception.Message}");
            return null;
        }
    }

    private static bool HasUniqueNodes(YamlNode root)
    {
        var seen = new HashSet<YamlNode>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<YamlNode>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var node = pending.Pop();
            if (!seen.Add(node))
            {
                return false;
            }

            switch (node)
            {
                case YamlMappingNode mapping:
                    foreach (var pair in mapping.Children)
                    {
                        pending.Push(pair.Key);
                        pending.Push(pair.Value);
                    }

                    break;
                case YamlSequenceNode sequence:
                    foreach (var child in sequence.Children)
                    {
                        pending.Push(child);
                    }

                    break;
            }
        }

        return true;
    }

    private static object? ConvertNode(YamlNode node, string path, List<string> errors)
    {
        switch (node)
        {
            case YamlScalarNode scalar:
                return new ParsedScalar(scalar.Value ?? string.Empty, IsPlain(scalar), IsNull(scalar));
            case YamlSequenceNode sequence:
                var items = new List<object?>();
                var index = 0;
                foreach (var child in sequence.Children)
                {
                    items.Add(ConvertNode(child, $"{path}[{index}]", errors));
                    index++;
                }

                return items;
            case YamlMappingNode mapping:
                var members = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var pair in mapping.Children)
                {
                    if (pair.Key is not YamlScalarNode key || key.Value is null)
                    {
                        errors.Add($"{path}: mapping keys must be strings.");
                        continue;
                    }

                    if (!members.TryAdd(key.Value, null))
                    {
                        errors.Add($"{path}.{key.Value}: declared more than once.");
                        continue;
                    }

                    members[key.Value] = ConvertNode(pair.Value, $"{path}.{key.Value}", errors);
                }

                return members;
            default:
                errors.Add($"{path}: unsupported YAML node.");
                return null;
        }
    }

    private static bool IsPlain(YamlScalarNode scalar) =>
        scalar.Tag.IsEmpty && scalar.Style is ScalarStyle.Plain or ScalarStyle.Any;

    private static bool IsNull(YamlScalarNode scalar) =>
        scalar.Tag.IsEmpty
            ? IsPlain(scalar) && scalar.Value is null or "" or "~" or "null" or "Null" or "NULL"
            : string.Equals(scalar.Tag.ToString(), "tag:yaml.org,2002:null", StringComparison.Ordinal);

    private static void WriteRoot(
        StringBuilder builder,
        object? value,
        PlaceholderValueKind kind,
        bool many,
        IReadOnlyList<PlaceholderField> fields)
    {
        if (many)
        {
            var items = value as IReadOnlyList<object?> ?? [];
            WriteSequence(builder, items, kind, fields, 0);
            return;
        }

        WriteRootSingle(builder, value, kind, fields);
    }

    private static void WriteRootSingle(
        StringBuilder builder,
        object? value,
        PlaceholderValueKind kind,
        IReadOnlyList<PlaceholderField> fields)
    {
        switch (kind)
        {
            case PlaceholderValueKind.Text:
            case PlaceholderValueKind.File:
                WriteRootText(builder, value as string ?? string.Empty);
                break;
            case PlaceholderValueKind.Number:
                builder.Append(FormatNumber(value)).Append('\n');
                break;
            case PlaceholderValueKind.Boolean:
                builder.Append(value is true ? "true" : "false").Append('\n');
                break;
            case PlaceholderValueKind.Record:
                WriteMapping(builder, value as IReadOnlyDictionary<string, object?>, fields, 0);
                break;
        }
    }

    private static void WriteRootText(StringBuilder builder, string text)
    {
        if (TryBlockHeader(text, out var header))
        {
            builder.Append(header).Append('\n');
            WriteBlockLines(builder, text, 2);
            return;
        }

        builder.Append(FormatScalar(text)).Append('\n');
    }

    private static void WriteMapping(
        StringBuilder builder,
        IReadOnlyDictionary<string, object?>? value,
        IReadOnlyList<PlaceholderField> fields,
        int indent,
        bool inlineFirst = false)
    {
        var wrote = false;
        foreach (var field in fields)
        {
            if (value is null || !value.TryGetValue(field.Id, out var fieldValue))
            {
                continue;
            }

            if (!wrote && inlineFirst)
            {
                builder.Append(FormatScalar(field.Id)).Append(':');
            }
            else
            {
                AppendIndent(builder, indent);
                builder.Append(FormatScalar(field.Id)).Append(':');
            }

            WriteAfterKey(builder, fieldValue, field.Kind, field.Fields ?? [], indent, field.Many);
            wrote = true;
        }

        if (!wrote)
        {
            if (inlineFirst)
            {
                builder.Append("{}\n");
            }
            else
            {
                AppendIndent(builder, indent);
                builder.Append("{}\n");
            }
        }
    }

    private static void WriteAfterKey(
        StringBuilder builder,
        object? value,
        PlaceholderValueKind kind,
        IReadOnlyList<PlaceholderField> fields,
        int indent,
        bool many)
    {
        if (many)
        {
            var items = value as IReadOnlyList<object?> ?? [];
            if (items.Count == 0)
            {
                builder.Append(" []\n");
                return;
            }

            builder.Append('\n');
            WriteSequence(builder, items, kind, fields, indent + 2);
            return;
        }

        switch (kind)
        {
            case PlaceholderValueKind.Text:
            case PlaceholderValueKind.File:
                var text = value as string ?? string.Empty;
                if (TryBlockHeader(text, out var header))
                {
                    builder.Append(' ').Append(header).Append('\n');
                    WriteBlockLines(builder, text, indent + 2);
                }
                else
                {
                    builder.Append(' ').Append(FormatScalar(text)).Append('\n');
                }

                break;
            case PlaceholderValueKind.Number:
                builder.Append(' ').Append(FormatNumber(value)).Append('\n');
                break;
            case PlaceholderValueKind.Boolean:
                builder.Append(' ').Append(value is true ? "true" : "false").Append('\n');
                break;
            case PlaceholderValueKind.Record:
                var mapping = value as IReadOnlyDictionary<string, object?>;
                if (mapping is null || mapping.Count == 0)
                {
                    builder.Append(" {}\n");
                }
                else
                {
                    builder.Append('\n');
                    WriteMapping(builder, mapping, fields, indent + 2);
                }

                break;
        }
    }

    private static void WriteSequence(
        StringBuilder builder,
        IReadOnlyList<object?> items,
        PlaceholderValueKind kind,
        IReadOnlyList<PlaceholderField> fields,
        int indent)
    {
        if (items.Count == 0)
        {
            AppendIndent(builder, indent);
            builder.Append("[]\n");
            return;
        }

        foreach (var item in items)
        {
            AppendIndent(builder, indent);
            builder.Append("- ");
            WriteSequenceItem(builder, item, kind, fields, indent + 2);
        }
    }

    private static void WriteSequenceItem(
        StringBuilder builder,
        object? value,
        PlaceholderValueKind kind,
        IReadOnlyList<PlaceholderField> fields,
        int keyIndent)
    {
        switch (kind)
        {
            case PlaceholderValueKind.Text:
            case PlaceholderValueKind.File:
                var text = value as string ?? string.Empty;
                if (TryBlockHeader(text, out var header))
                {
                    builder.Append(header).Append('\n');
                    WriteBlockLines(builder, text, keyIndent);
                }
                else
                {
                    builder.Append(FormatScalar(text)).Append('\n');
                }

                break;
            case PlaceholderValueKind.Number:
                builder.Append(FormatNumber(value)).Append('\n');
                break;
            case PlaceholderValueKind.Boolean:
                builder.Append(value is true ? "true" : "false").Append('\n');
                break;
            case PlaceholderValueKind.Record:
                var mapping = value as IReadOnlyDictionary<string, object?>;
                if (mapping is null || mapping.Count == 0)
                {
                    builder.Append("{}\n");
                }
                else
                {
                    WriteMapping(builder, mapping, fields, keyIndent, inlineFirst: true);
                }

                break;
        }
    }

    private static bool TryBlockHeader(string text, out string header)
    {
        header = string.Empty;
        text = text.Replace("\r\n", "\n").Replace('\r', '\n');
        if (!text.Contains('\n') || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var lines = text.Split('\n');
        var firstNonEmpty = lines.FirstOrDefault(line => line.Length > 0);
        if (firstNonEmpty is null || firstNonEmpty[0] == '\t')
        {
            return false;
        }

        var indentationIndicator = firstNonEmpty[0] == ' ' ? "2" : string.Empty;

        foreach (var line in lines)
        {
            if (line.Length > 0 && line[^1] is ' ' or '\t')
            {
                return false;
            }

            if (line.Length > 0 && line[0] == '\t')
            {
                return false;
            }
        }

        if (text.Any(character => char.IsControl(character) && character is not ('\n' or '\t')))
        {
            return false;
        }

        header = "|"
            + indentationIndicator
            + (text.EndsWith("\n\n", StringComparison.Ordinal)
                ? "+"
                : text.EndsWith('\n')
                    ? string.Empty
                    : "-");
        return true;
    }

    private static void WriteBlockLines(StringBuilder builder, string text, int indent)
    {
        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');
        var count = lines.Length;
        if (normalized.EndsWith('\n'))
        {
            count--;
        }

        for (var index = 0; index < count; index++)
        {
            var line = lines[index];
            if (line.Length > 0)
            {
                AppendIndent(builder, indent);
                builder.Append(line);
            }

            builder.Append('\n');
        }
    }

    private static string FormatScalar(string value)
    {
        if (value.Length == 0 || !CanUsePlain(value))
        {
            return Quote(value);
        }

        return value;
    }

    private static bool CanUsePlain(string value)
    {
        if (value.Length == 0
            || value[0] is ' ' or '\t'
            || value[^1] is ' ' or '\t'
            || value.Any(character => char.IsControl(character))
            || value.Contains(": ", StringComparison.Ordinal)
            || value.Contains(" #", StringComparison.Ordinal)
            || value.Contains('\t')
            || value.StartsWith("...", StringComparison.Ordinal)
            || value.EndsWith(':'))
        {
            return false;
        }

        if (PlainIndicators.Contains(value[0]))
        {
            return false;
        }

        var lower = value.ToLowerInvariant();
        if (lower is "true" or "false" or "yes" or "no" or "on" or "off" or "null" or "~"
            or "y" or "n" or ".inf" or "+.inf" or "-.inf" or ".nan")
        {
            return false;
        }

        return !NumberPattern.IsMatch(value) && !DatePattern.IsMatch(value) && !TimePattern.IsMatch(value);
    }

    private static string Quote(string value)
    {
        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');
        foreach (var character in value)
        {
            switch (character)
            {
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\\':
                    builder.Append("\\\\");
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

        builder.Append('"');
        return builder.ToString();
    }

    private static string FormatNumber(object? value) => value switch
    {
        decimal number => number.ToString(CultureInfo.InvariantCulture),
        _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)
    };

    private static void AppendIndent(StringBuilder builder, int indent)
    {
        if (indent > 0)
        {
            builder.Append(' ', indent);
        }
    }
}
