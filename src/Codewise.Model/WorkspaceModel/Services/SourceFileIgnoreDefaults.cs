using System.Text;

using Codewise.Model.ArchitectureModel;
using Codewise.Model.Shared;

namespace Codewise.Model.WorkspaceModel;

/// <summary>The ignore file that lives beside the architecture model.</summary>
public static class SourceFileIgnoreDefaults
{
    public const string FileName = "ignore";

    private static readonly string[] BuiltInRules =
    [
        ".git/",
        ".vs/",
        "node_modules/",
        "bin/",
        "obj/",
        "dist/",
        "build/",
        "TestResults/",
    ];

    /// <summary>Defaults for the conventional <c>.codewise</c> data directory.</summary>
    public static string Content => Create(".codewise");

    /// <summary>
    /// Builds the built-in rules and ignores the workspace's actual data directory instead of
    /// assuming it is called <c>.codewise</c>. No directory rule is emitted when the data
    /// directory is the workspace root or lies outside it, because either case would ignore
    /// every file or nothing the inventory can see.
    /// </summary>
    public static string Create(string dataDirectoryRelativePath)
    {
        var directory = NormalizeDirectory(dataDirectoryRelativePath);
        var builder = new StringBuilder();
        builder.AppendLine("# Source files that Codewise does not need to control.");
        builder.AppendLine("# Patterns use gitignore syntax and are relative to codewise.yaml.");
        if (directory.Length > 0)
        {
            builder.Append(directory).AppendLine("/");
        }

        foreach (var rule in BuiltInRules)
        {
            builder.AppendLine(rule);
        }

        return builder.ToString();
    }

    private static string NormalizeDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var normalized = path.Replace('\\', '/').Trim();
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        normalized = normalized.Trim('/');
        if (normalized is "." or "" || normalized == ".." || normalized.StartsWith("../", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        return normalized;
    }
}
