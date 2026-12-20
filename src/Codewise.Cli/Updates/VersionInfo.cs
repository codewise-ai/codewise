using System.Reflection;

namespace Codewise.Cli.Updates;

/// <summary>Reads the single version source stamped onto the assembly at build time.</summary>
public static class VersionInfo
{
    public const string ProductName = "Codewise";

    public static string Current { get; } = Resolve();

    public static SemanticVersion CurrentVersion { get; } = SemanticVersion.ParseFromInformational(Current);

    /// <summary>The concise SemVer version without build metadata (commit hash).</summary>
    public static string Short => CurrentVersion.ToString();

    public static string Format(bool full) => full ? Current : Short;

    private static string Resolve()
    {
        var assembly = typeof(VersionInfo).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            return informational;
        }

        var version = assembly.GetName().Version;
        return version is null
            ? "0.0.0"
            : $"{version.Major}.{version.Minor}.{(version.Build < 0 ? 0 : version.Build)}";
    }
}
