using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Codewise.Application.Shared.Ports;

using Codewise.Infrastructure.Shared;

namespace Codewise.Infrastructure.Development;

/// <summary>
/// Shared JSON + file-sidecar engine for one placeholder value directory. Component,
/// capability-slot and recipe-component values pass different base directories but use the
/// same document shape, conventional file names, validation rules, and hashing.
/// </summary>
internal sealed class PlaceholderValueDocumentStore(AssetFileStore files)
{
    private static readonly JsonSerializerOptions IndentedJson = new()
    {
        WriteIndented = true
    };

    public PlaceholderValueAsset? Read(
        string valueDirectory,
        string placeholderId,
        ComponentPlaceholder? placeholder)
    {
        var path = DocumentPath(valueDirectory, placeholderId);
        if (!files.Exists(path))
        {
            return null;
        }

        var stored = files.Read(path, Describe(placeholderId));
        var fileContents = new Dictionary<string, string>(StringComparer.Ordinal);
        var root = ParseJson(stored.Content, Describe(placeholderId));
        if (!TryGetString(root["id"], out var id) || !string.Equals(id, placeholderId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Placeholder value '{placeholderId}' has a mismatched id in its stored document.");
        }

        var value = placeholder is null
            ? ToValue(root["value"])
            : ParseValue(valueDirectory, placeholderId, placeholder, root, fileContents);
        return new PlaceholderValueAsset(value, Hash(stored.Content, fileContents));
    }

    public PlaceholderValueAsset Save(
        string valueDirectory,
        string placeholderId,
        ComponentPlaceholder placeholder,
        object? value,
        string? expectedSha256)
    {
        ArgumentNullException.ThrowIfNull(placeholder);
        if (expectedSha256 is not null)
        {
            var current = Read(valueDirectory, placeholderId, placeholder);
            if (current is null
                || !CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(current.Sha256),
                    Convert.FromHexString(expectedSha256)))
            {
                throw new SpecificationAssetConflictException(Describe(placeholderId));
            }
        }

        var collector = new FileCollector();
        var root = BuildRoot(placeholder, value, collector);
        var json = root.ToJsonString(IndentedJson);
        foreach (var (fileName, content) in collector.Files)
        {
            files.Overwrite(FileAssetPath(valueDirectory, fileName), content, Describe(placeholderId));
        }

        files.Overwrite(DocumentPath(valueDirectory, placeholderId), json, Describe(placeholderId));
        DeleteStaleFiles(valueDirectory, placeholderId, collector.Files.Keys);
        return new PlaceholderValueAsset(value, Hash(json, collector.Files));
    }

    public void Delete(string valueDirectory, string placeholderId)
    {
        files.Delete(DocumentPath(valueDirectory, placeholderId));
        var directory = files.ResolvePath(FileDirectory(valueDirectory));
        if (!Directory.Exists(directory))
        {
            return;
        }

        foreach (var path in Directory.EnumerateFiles(directory, $"{placeholderId}-*.txt"))
        {
            File.Delete(path);
        }
    }

    private JsonObject BuildRoot(
        ComponentPlaceholder placeholder, object? value, FileCollector collector)
    {
        var root = new JsonObject { ["id"] = placeholder.Id };
        if (placeholder.Kind == PlaceholderValueKind.File)
        {
            if (placeholder.Many)
            {
                var items = value as IReadOnlyList<object?> ?? [];
                var array = new JsonArray();
                foreach (var item in items)
                {
                    var index = collector.Add(placeholder.Id, null, item as string ?? string.Empty);
                    array.Add(new JsonObject
                    {
                        ["id"] = placeholder.Id,
                        ["value"] = "file",
                        ["index"] = index
                    });
                }

                root["value"] = array;
            }
            else
            {
                var index = collector.Add(placeholder.Id, null, value as string ?? string.Empty);
                root["value"] = "file";
                root["index"] = index;
            }

            return root;
        }

        if (placeholder.Kind == PlaceholderValueKind.Record)
        {
            root["value"] = BuildRecordValue(placeholder, value, collector);
            return root;
        }

        root["value"] = ToNode(value);
        return root;
    }

    private JsonNode? BuildRecordValue(
        ComponentPlaceholder placeholder, object? value, FileCollector collector)
    {
        if (placeholder.Many)
        {
            var items = value as IReadOnlyList<object?> ?? [];
            return new JsonArray(items
                .Select(item => BuildRecordObject(placeholder, item, collector))
                .ToArray());
        }

        return BuildRecordObject(placeholder, value, collector);
    }

    private JsonObject BuildRecordObject(
        ComponentPlaceholder placeholder, object? value, FileCollector collector)
    {
        var members = value as IReadOnlyDictionary<string, object?>
            ?? new Dictionary<string, object?>(StringComparer.Ordinal);
        var result = new JsonObject();
        foreach (var field in placeholder.Fields ?? [])
        {
            if (field.Kind == PlaceholderValueKind.Record)
            {
                throw new InvalidOperationException(
                    $"Placeholder '{placeholder.Id}' field '{field.Id}' cannot be a record; "
                    + "a record cannot contain another record.");
            }

            if (!members.TryGetValue(field.Id, out var fieldValue))
            {
                continue;
            }

            var envelope = new JsonObject { ["id"] = field.Id };
            if (field.Kind == PlaceholderValueKind.File)
            {
                var index = collector.Add(placeholder.Id, field.Id, fieldValue as string ?? string.Empty);
                envelope["value"] = "file";
                envelope["index"] = index;
            }
            else
            {
                envelope["value"] = ToNode(fieldValue);
            }

            result[field.Id] = envelope;
        }

        return result;
    }

    private object? ParseValue(
        string valueDirectory,
        string placeholderId,
        ComponentPlaceholder placeholder,
        JsonObject root,
        Dictionary<string, string> files)
    {
        if (placeholder.Kind == PlaceholderValueKind.File)
        {
            return placeholder.Many
                ? ParseFileArray(valueDirectory, placeholderId, null, root["value"], files)
                : ParseFileEnvelope(valueDirectory, placeholderId, null, root, files);
        }

        if (placeholder.Kind == PlaceholderValueKind.Record)
        {
            return ParseRecordValue(valueDirectory, placeholderId, placeholder, root["value"], files);
        }

        return ParseRaw(root["value"], placeholder.Kind, placeholder.Many);
    }

    private object? ParseRecordValue(
        string valueDirectory,
        string placeholderId,
        ComponentPlaceholder placeholder,
        JsonNode? node,
        Dictionary<string, string> files)
    {
        if (placeholder.Many)
        {
            if (node is not JsonArray array)
            {
                throw new InvalidOperationException(
                    $"Placeholder '{placeholder.Id}' is a record list and must store an array.");
            }

            return array
                .Select(item => ParseRecordObject(valueDirectory, placeholderId, placeholder, item, files))
                .ToList();
        }

        return ParseRecordObject(valueDirectory, placeholderId, placeholder, node, files);
    }

    private Dictionary<string, object?> ParseRecordObject(
        string valueDirectory,
        string placeholderId,
        ComponentPlaceholder placeholder,
        JsonNode? node,
        Dictionary<string, string> files)
    {
        if (node is not JsonObject record)
        {
            throw new InvalidOperationException(
                $"Placeholder '{placeholder.Id}' is a record and must store an object.");
        }

        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        var declared = placeholder.Fields?.ToDictionary(field => field.Id, StringComparer.Ordinal)
            ?? new Dictionary<string, PlaceholderField>(StringComparer.Ordinal);
        foreach (var (fieldId, fieldNode) in record)
        {
            if (!declared.TryGetValue(fieldId, out var field))
            {
                result[fieldId] = ToValue(fieldNode);
                continue;
            }

            if (field.Kind == PlaceholderValueKind.Record)
            {
                throw new InvalidOperationException(
                    $"Placeholder '{placeholder.Id}' field '{fieldId}' cannot be a record; "
                    + "a record cannot contain another record.");
            }

            if (fieldNode is not JsonObject envelope)
            {
                throw new InvalidOperationException(
                    $"Field '{fieldId}' of placeholder '{placeholder.Id}' must be an object envelope.");
            }

            if (!TryGetString(envelope["id"], out var envelopeId)
                || !string.Equals(envelopeId, fieldId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Field '{fieldId}' of placeholder '{placeholder.Id}' has a mismatched id.");
            }

            result[fieldId] = field.Kind == PlaceholderValueKind.File
                ? ParseFileEnvelope(valueDirectory, placeholderId, field.Id, envelope, files)
                : ParseRaw(envelope["value"], field.Kind, field.Many);
        }

        return result;
    }

    private object? ParseFileArray(
        string valueDirectory,
        string placeholderId,
        string? fieldId,
        JsonNode? node,
        Dictionary<string, string> files)
    {
        if (node is not JsonArray array)
        {
            throw new InvalidOperationException(
                $"File placeholder '{placeholderId}' is many and must store an array.");
        }

        return array
            .Select(item => item as JsonObject
                ?? throw new InvalidOperationException(
                    $"File placeholder '{placeholderId}' has a non-object item."))
            .Select(item => ParseFileEnvelope(valueDirectory, placeholderId, fieldId, item, files))
            .ToList();
    }

    private string ParseFileEnvelope(
        string valueDirectory,
        string placeholderId,
        string? fieldId,
        JsonObject envelope,
        Dictionary<string, string> fileContents)
    {
        if (!TryGetString(envelope["value"], out var marker)
            || !string.Equals(marker, "file", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"File value of placeholder '{placeholderId}' must declare value 'file'.");
        }

        if (!TryGetString(envelope["index"], out var index) || string.IsNullOrWhiteSpace(index))
        {
            throw new InvalidOperationException(
                $"File value of placeholder '{placeholderId}' must declare a string index.");
        }

        var fileName = FileName(placeholderId, fieldId, index);
        var stored = files.Read(
            FileAssetPath(valueDirectory, fileName),
            $"file '{fileName}'");
        fileContents[fileName] = stored.Content;
        return stored.Content;
    }

    private object? ParseRaw(JsonNode? node, PlaceholderValueKind kind, bool many)
    {
        if (many)
        {
            if (node is not JsonArray array)
            {
                throw new InvalidOperationException("A many value must store an array.");
            }

            return array.Select(item => ParseSingle(item, kind)).ToList();
        }

        return ParseSingle(node, kind);
    }

    private static object? ParseSingle(JsonNode? node, PlaceholderValueKind kind) => kind switch
    {
        PlaceholderValueKind.Text => GetString(node, "text"),
        PlaceholderValueKind.File => GetString(node, "file"),
        PlaceholderValueKind.Number => GetNumber(node),
        PlaceholderValueKind.Boolean => GetBoolean(node),
        _ => throw new InvalidOperationException(
            $"The value type '{kind.ToWireValue()}' is not a scalar.")
    };

    private string Hash(string json, IReadOnlyDictionary<string, string> files)
    {
        var builder = new StringBuilder(json);
        foreach (var (fileName, content) in files.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            builder.Append('\n').Append(fileName).Append('\n').Append(content);
        }

        return AssetFileStore.Hash(Encoding.UTF8.GetBytes(builder.ToString()));
    }

    private void DeleteStaleFiles(
        string valueDirectory,
        string placeholderId,
        IEnumerable<string> currentFiles)
    {
        var directory = files.ResolvePath(FileDirectory(valueDirectory));
        if (!Directory.Exists(directory))
        {
            return;
        }

        var keep = currentFiles.ToHashSet(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(directory, $"{placeholderId}-*.txt"))
        {
            if (!keep.Contains(Path.GetFileName(path)))
            {
                File.Delete(path);
            }
        }
    }

    private static JsonObject ParseJson(string content, string asset)
    {
        try
        {
            return JsonNode.Parse(content) as JsonObject
                ?? throw new InvalidOperationException($"The {asset} must be a JSON object.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The {asset} is not valid JSON: {exception.Message}", exception);
        }
    }

    private static JsonNode? ToNode(object? value) => value switch
    {
        null => null,
        string text => JsonValue.Create(text),
        decimal number => JsonValue.Create(number),
        int number => JsonValue.Create(number),
        long number => JsonValue.Create(number),
        double number => JsonValue.Create(number),
        bool flag => JsonValue.Create(flag),
        IReadOnlyList<object?> list => new JsonArray(list.Select(ToNode).ToArray()),
        IReadOnlyDictionary<string, object?> map => new JsonObject(
            map.Select(pair => KeyValuePair.Create(pair.Key, ToNode(pair.Value)))),
        _ => JsonValue.Create(value.ToString())
    };

    private static object? ToValue(JsonNode? node)
    {
        if (node is null)
        {
            return null;
        }

        if (node is JsonObject map)
        {
            return map.ToDictionary(
                pair => pair.Key,
                pair => ToValue(pair.Value),
                StringComparer.Ordinal);
        }

        if (node is JsonArray array)
        {
            return array.Select(ToValue).ToList();
        }

        if (node is JsonValue value)
        {
            if (value.TryGetValue<bool>(out var flag)) return flag;
            if (value.TryGetValue<decimal>(out var number)) return number;
            if (value.TryGetValue<string>(out var text)) return text;
        }

        return node.ToString();
    }

    private static bool TryGetString(JsonNode? node, out string value)
    {
        if (node is JsonValue scalar && scalar.TryGetValue<string>(out var text))
        {
            value = text;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static string GetString(JsonNode? node, string subject) =>
        TryGetString(node, out var value)
            ? value
            : throw new InvalidOperationException($"The {subject} value must be a string.");

    private static decimal GetNumber(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<decimal>(out var number)
            ? number
            : throw new InvalidOperationException("The number value must be numeric.");

    private static bool GetBoolean(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<bool>(out var flag)
            ? flag
            : throw new InvalidOperationException("The boolean value must be true or false.");

    private static string Describe(string placeholderId) => $"placeholder '{placeholderId}'";

    private static string DocumentPath(string valueDirectory, string placeholderId) =>
        $"{valueDirectory}/{Escape(placeholderId)}.json";

    private static string FileDirectory(string valueDirectory) =>
        $"{valueDirectory}/file";

    private static string FileAssetPath(string valueDirectory, string fileName) =>
        $"{FileDirectory(valueDirectory)}/{Escape(fileName)}";

    private static string Escape(string value) => Uri.EscapeDataString(value);

    private static string FileName(string placeholderId, string? fieldId, string index) =>
        fieldId is null
            ? $"{placeholderId}-{index}.txt"
            : $"{placeholderId}-{fieldId}-{index}.txt";

    private sealed class FileCollector
    {
        private int _next;

        public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

        public string Add(string ownerId, string? fieldId, string content)
        {
            var index = _next.ToString(CultureInfo.InvariantCulture);
            _next++;
            var fileName = FileName(ownerId, fieldId, index);
            Files[fileName] = content;
            return index;
        }
    }
}
