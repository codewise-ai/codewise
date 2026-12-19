using System.Globalization;

using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// Binds technology-neutral parsed values to their declared placeholder shapes. This service is
/// the single home of the placeholder meaning rules: type coercion, required and unknown
/// members, keyed array items, and emptiness. Parsing and formatting stay in the application's
/// representation port; this type only receives a technology-neutral parsed value graph.
/// </summary>
public sealed class PlaceholderValueBinder
{
    public PlaceholderBinding Bind(
        IReadOnlyList<ComponentPlaceholder> declared,
        IReadOnlyDictionary<string, object?> parsedValues)
    {
        ArgumentNullException.ThrowIfNull(declared);
        ArgumentNullException.ThrowIfNull(parsedValues);

        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        var errors = new List<string>();
        foreach (var placeholder in declared)
        {
            var path = $"placeholders[\"{placeholder.Id}\"]";
            if (!parsedValues.TryGetValue(placeholder.Id, out var parsed))
            {
                errors.Add($"{path}: a value is required.");
                continue;
            }

            if (!TryBind(parsed, placeholder, path, out var value, out var valueErrors))
            {
                errors.AddRange(valueErrors);
                continue;
            }

            values[placeholder.Id] = value;
        }

        return new PlaceholderBinding(values, errors);
    }

    private static bool TryBind(
        object? parsed,
        ComponentPlaceholder placeholder,
        string path,
        out object? value,
        out IReadOnlyList<string> errors)
    {
        value = null;
        if (placeholder.Kind is PlaceholderValueKind.Text or PlaceholderValueKind.File
            && parsed is ParsedScalar text
            && !text.IsNull
            && text.Value.Length == 0)
        {
            value = placeholder.Many ? Array.Empty<string>() : string.Empty;
            errors = [];
            return true;
        }

        var validation = ValidateValue(
            parsed, placeholder.Kind, placeholder.Many, placeholder.Fields ?? [], path);
        errors = validation.Errors;
        if (!validation.IsValid)
        {
            return false;
        }

        value = validation.Value;
        return true;
    }

    public static string Describe(ComponentPlaceholder placeholder) =>
        $"placeholders[\"{placeholder.Id}\"]: expected {DescribeShape(placeholder.Kind, placeholder.Many, placeholder.Fields ?? [])}.";

    private static PlaceholderValueValidation ValidateValue(
        object? value,
        PlaceholderValueKind kind,
        bool many,
        IReadOnlyList<PlaceholderField> fields,
        string path)
    {
        var errors = new List<string>();
        var bound = ValidateValueCore(value, kind, many, fields, path, errors);
        return errors.Count == 0
            ? new PlaceholderValueValidation(true, bound, [])
            : new PlaceholderValueValidation(false, null, errors);
    }

    private static object? ValidateValueCore(
        object? value,
        PlaceholderValueKind kind,
        bool many,
        IReadOnlyList<PlaceholderField> fields,
        string path,
        List<string> errors)
    {
        if (many)
        {
            if (value is not IReadOnlyList<object?> sequence)
            {
                errors.Add(
                    $"{path}: expected an array of {Describe(kind)} values because the placeholder is declared many.");
                return null;
            }

            var items = new List<object?>();
            var index = 0;
            foreach (var child in sequence)
            {
                items.Add(ValidateSingle(child, kind, fields, $"{path}[{index}]", errors));
                index++;
            }

            return kind is PlaceholderValueKind.Text or PlaceholderValueKind.File
                ? items.Select(item => item as string ?? string.Empty).ToList()
                : items;
        }

        return ValidateSingle(value, kind, fields, path, errors);
    }

    private static object? ValidateSingle(
        object? value,
        PlaceholderValueKind kind,
        IReadOnlyList<PlaceholderField> fields,
        string path,
        List<string> errors)
    {
        switch (kind)
        {
            case PlaceholderValueKind.Text:
            case PlaceholderValueKind.File:
                if (value is ParsedScalar text && !text.IsNull)
                {
                    return text.Value;
                }

                errors.Add($"{path}: expected a string.");
                return null;
            case PlaceholderValueKind.Number:
                if (value is ParsedScalar number
                    && number.IsPlain
                    && !number.IsNull
                    && decimal.TryParse(
                        number.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                {
                    return parsed;
                }

                errors.Add($"{path}: expected a number.");
                return null;
            case PlaceholderValueKind.Boolean:
                if (value is ParsedScalar boolean
                    && boolean.IsPlain
                    && !boolean.IsNull
                    && (string.Equals(boolean.Value, "true", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(boolean.Value, "false", StringComparison.OrdinalIgnoreCase)))
                {
                    return string.Equals(boolean.Value, "true", StringComparison.OrdinalIgnoreCase);
                }

                errors.Add($"{path}: expected a boolean.");
                return null;
            case PlaceholderValueKind.Record:
                if (value is IReadOnlyDictionary<string, object?> mapping)
                {
                    return ValidateMapping(mapping, fields, path, errors);
                }

                errors.Add($"{path}: expected an object.");
                return null;
            default:
                errors.Add($"{path}: the declared value type is not supported.");
                return null;
        }
    }

    private static Dictionary<string, object?> ValidateMapping(
        IReadOnlyDictionary<string, object?> mapping,
        IReadOnlyList<PlaceholderField> fields,
        string path,
        List<string> errors)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            var fieldPath = $"{path}.{field.Id}";
            if (!mapping.TryGetValue(field.Id, out var member))
            {
                if (field.Required)
                {
                    errors.Add($"{fieldPath}: a value is required.");
                }

                continue;
            }

            result[field.Id] = ValidateValueCore(
                member, field.Kind, field.Many, field.Fields ?? [], fieldPath, errors);
        }

        var declared = fields.Select(field => field.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var unknown in mapping.Keys.Where(name => !declared.Contains(name)))
        {
            errors.Add($"{path}.{unknown}: unknown member.");
        }

        return result;
    }

    private static string DescribeShape(
        PlaceholderValueKind kind, bool many, IReadOnlyList<PlaceholderField> fields) => kind switch
    {
        PlaceholderValueKind.Text => many ? "a YAML sequence of strings" : "text",
        PlaceholderValueKind.Number => many ? "a YAML sequence of numbers" : "a number",
        PlaceholderValueKind.Boolean => many ? "a YAML sequence of booleans" : "a boolean",
        PlaceholderValueKind.File => many ? "a YAML sequence of file paths" : "a file path",
        PlaceholderValueKind.Record =>
            $"{(many ? "a YAML sequence of objects" : "an object")} with fields "
            + DescribeFields(fields),
        _ => "a value"
    };

    private static string Describe(PlaceholderValueKind kind) => kind switch
    {
        PlaceholderValueKind.Text => "string",
        PlaceholderValueKind.Number => "number",
        PlaceholderValueKind.Boolean => "boolean",
        PlaceholderValueKind.File => "string",
        PlaceholderValueKind.Record => "object",
        _ => "value"
    };

    private static string DescribeFields(IReadOnlyList<PlaceholderField> fields) =>
        string.Join(", ", fields.Select(DescribeField));

    private static string DescribeField(PlaceholderField field)
    {
        var annotation = field.Many ? ", many" : string.Empty;
        var required = field.Required ? ", required" : string.Empty;
        var nested = field.Kind == PlaceholderValueKind.Record
            ? $": {DescribeFields(field.Fields ?? [])}"
            : string.Empty;
        return $"{field.Id} ({Describe(field.Kind)}{annotation}{required}{nested})";
    }
}

public sealed record PlaceholderValueValidation(
    bool IsValid,
    object? Value,
    IReadOnlyList<string> Errors);
