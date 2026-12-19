using System.Text.Json;

using Codewise.Application.Workspace.Contracts;
using Codewise.Application.Workspace.Ports;

namespace Codewise.Infrastructure.Workspace;

/// <summary>
/// Reads and writes the workspace configuration as a small YAML file. The file is created
/// with exclusive CreateNew semantics so a concurrent initialization cannot overwrite an
/// existing workspace, and every read enforces exactly one codewiseDirectory and port
/// setting.
/// </summary>
public sealed class YamlCodewiseConfigurationStore : ICodewiseConfigurationStore
{
    public const string ConfigurationFileName = "codewise.yaml";

    public bool Exists(string sourceDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        return File.Exists(GetConfigurationPath(sourceDirectory));
    }

    public string GetConfigurationPath(string sourceDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        return Path.Combine(Path.GetFullPath(sourceDirectory), ConfigurationFileName);
    }

    public CodewiseConfiguration Read(string sourceDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        var sourcePath = Path.GetFullPath(sourceDirectory);
        var configurationPath = Path.Combine(sourcePath, ConfigurationFileName);
        if (!File.Exists(configurationPath))
        {
            throw new FileNotFoundException($"Codewise is not initialized in '{sourcePath}'. Run 'codewise init' first.", configurationPath);
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(configurationPath))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            var separator = trimmed.IndexOf(':');
            if (separator <= 0)
            {
                throw new InvalidDataException($"Invalid setting in '{configurationPath}': {line}");
            }

            var key = trimmed[..separator].Trim();
            var value = ParseYamlString(trimmed[(separator + 1)..].Trim(), configurationPath);
            if (key is not ("codewiseDirectory" or "port") || !values.TryAdd(key, value))
            {
                throw new InvalidDataException($"Unknown or duplicate setting '{key}' in '{configurationPath}'.");
            }
        }

        if (!values.TryGetValue("codewiseDirectory", out var codewiseDirectory))
        {
            throw new InvalidDataException($"The configuration '{configurationPath}' must define codewiseDirectory and port.");
        }

        var port = ReadPort(values, configurationPath);
        if (string.IsNullOrWhiteSpace(codewiseDirectory))
        {
            throw new InvalidDataException($"The configuration '{configurationPath}' has an empty codewiseDirectory.");
        }

        return new CodewiseConfiguration(port, codewiseDirectory);
    }

    public void WriteNew(string sourceDirectory, CodewiseConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        var sourcePath = Path.GetFullPath(sourceDirectory);
        var configurationPath = Path.Combine(sourcePath, ConfigurationFileName);
        var yaml = $"codewiseDirectory: {JsonSerializer.Serialize(configuration.CodewiseDirectory)}{Environment.NewLine}"
            + $"port: {configuration.Port}{Environment.NewLine}";
        try
        {
            using var stream = new FileStream(configurationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream);
            writer.Write(yaml);
        }
        catch (IOException) when (File.Exists(configurationPath))
        {
            throw new InvalidOperationException(
                $"Codewise is already initialized in '{sourcePath}'. Initialization can only be run once.");
        }
    }

    private static int ReadPort(IReadOnlyDictionary<string, string> values, string configurationPath)
    {
        if (!values.TryGetValue("port", out var portText) || !int.TryParse(portText, out var port))
        {
            throw new InvalidDataException($"The configuration '{configurationPath}' must define a numeric port.");
        }

        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException("port", "Port must be between 1 and 65535.");
        }

        return port;
    }

    private static string ParseYamlString(string value, string configurationPath)
    {
        if (value.StartsWith('"'))
        {
            try
            {
                return JsonSerializer.Deserialize<string>(value)
                    ?? throw new InvalidDataException($"Invalid string value in '{configurationPath}'.");
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException($"Invalid quoted value in '{configurationPath}'.", exception);
            }
        }

        if (value.StartsWith('\''))
        {
            if (value.Length < 2 || value[^1] != '\'')
            {
                throw new InvalidDataException($"Invalid quoted value in '{configurationPath}'.");
            }

            return value[1..^1].Replace("''", "'", StringComparison.Ordinal);
        }

        return value;
    }
}
