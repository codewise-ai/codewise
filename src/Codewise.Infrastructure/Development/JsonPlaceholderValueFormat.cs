using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Codewise.Infrastructure.Development;

/// <summary>
/// Reads and writes placeholder values as JSON. JSON is the caller-facing
/// representation for the UI and MCP: the editor receives the document it can
/// render and sends exactly the document it wrote. Stored documents are already
/// JSON, so this adapter never touches YAML.
/// </summary>
public sealed class JsonPlaceholderValueFormat : IPlaceholderValueFormat
{
    public bool TryParse(
        string raw,
        string path,
        out object? value,
        out IReadOnlyList<string> errors)
    {
        var messages = new List<string>();
        value = null;
        var text = (raw ?? string.Empty).TrimStart('\uFEFF');
        if (string.IsNullOrWhiteSpace(text))
        {
            // An empty submission is not a syntax error: the domain decides what an empty
            // raw value means for each declared shape. An empty string is the neutral form.
            value = new ParsedScalar(string.Empty, IsPlain: false, IsNull: false);
            errors = messages;
            return true;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            value = Convert(document.RootElement, path, messages);
        }
        catch (JsonException exception)
        {
            messages.Add($"{path}: invalid JSON. {exception.Message}");
        }

        errors = messages;
        return messages.Count == 0;
    }

    public string Format(object? value, ComponentPlaceholder placeholder)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
        {
            Write(writer, value, placeholder.Kind, placeholder.Many, placeholder.Fields ?? []);
        }

        var json = Encoding.UTF8
            .GetString(buffer.ToArray())
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        return json + "\n";
    }

    private static object? Convert(JsonElement element, string path, List<string> errors)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return new ParsedScalar(
                    element.GetString() ?? string.Empty,
                    IsPlain: false,
                    IsNull: false);
            case JsonValueKind.Number:
                return new ParsedScalar(element.GetRawText(), IsPlain: true, IsNull: false);
            case JsonValueKind.True:
            case JsonValueKind.False:
                return new ParsedScalar(element.GetRawText(), IsPlain: true, IsNull: false);
            case JsonValueKind.Null:
                return new ParsedScalar("null", IsPlain: true, IsNull: true);
            case JsonValueKind.Array:
                var items = new List<object?>();
                var index = 0;
                foreach (var child in element.EnumerateArray())
                {
                    items.Add(Convert(child, $"{path}[{index}]", errors));
                    index++;
                }

                return items;
            case JsonValueKind.Object:
                var members = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var property in element.EnumerateObject())
                {
                    if (!members.TryAdd(property.Name, null))
                    {
                        errors.Add($"{path}.{property.Name}: declared more than once.");
                        continue;
                    }

                    members[property.Name] = Convert(property.Value, $"{path}.{property.Name}", errors);
                }

                return members;
            default:
                errors.Add($"{path}: unsupported JSON value.");
                return null;
        }
    }

    private static void Write(
        Utf8JsonWriter writer,
        object? value,
        PlaceholderValueKind kind,
        bool many,
        IReadOnlyList<PlaceholderField> fields)
    {
        if (many)
        {
            writer.WriteStartArray();
            foreach (var item in value as IReadOnlyList<object?> ?? [])
            {
                WriteSingle(writer, item, kind, fields);
            }

            writer.WriteEndArray();
            return;
        }

        WriteSingle(writer, value, kind, fields);
    }

    private static void WriteSingle(
        Utf8JsonWriter writer,
        object? value,
        PlaceholderValueKind kind,
        IReadOnlyList<PlaceholderField> fields)
    {
        switch (kind)
        {
            case PlaceholderValueKind.Text:
            case PlaceholderValueKind.File:
                writer.WriteStringValue(
                    value is ParsedScalar text ? text.Value : value as string ?? string.Empty);
                break;
            case PlaceholderValueKind.Number:
                writer.WriteNumberValue(ToDecimal(value));
                break;
            case PlaceholderValueKind.Boolean:
                writer.WriteBooleanValue(
                    value is ParsedScalar flag
                        ? string.Equals(flag.Value, "true", StringComparison.OrdinalIgnoreCase)
                        : value is true);
                break;
            case PlaceholderValueKind.Record:
                WriteRecord(writer, value as IReadOnlyDictionary<string, object?>, fields);
                break;
        }
    }

    private static void WriteRecord(
        Utf8JsonWriter writer,
        IReadOnlyDictionary<string, object?>? value,
        IReadOnlyList<PlaceholderField> fields)
    {
        writer.WriteStartObject();
        if (value is not null)
        {
            foreach (var field in fields)
            {
                if (!value.TryGetValue(field.Id, out var fieldValue))
                {
                    continue;
                }

                writer.WritePropertyName(field.Id);
                Write(writer, fieldValue, field.Kind, field.Many, field.Fields ?? []);
            }
        }

        writer.WriteEndObject();
    }

    private static decimal ToDecimal(object? value) => value switch
    {
        decimal number => number,
        ParsedScalar scalar
            when decimal.TryParse(
                scalar.Value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var parsed) => parsed,
        ParsedScalar => 0m,
        null => 0m,
        _ => System.Convert.ToDecimal(value, CultureInfo.InvariantCulture)
    };
}
