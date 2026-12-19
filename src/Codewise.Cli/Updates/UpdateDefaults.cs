namespace Codewise.Cli.Updates;

/// <summary>
/// Release location and channel manifest URL conventions shared by the installer scripts and
/// the update command. Releases live at <c>{base}/download/{tag}/{asset}</c>; each release
/// carries <c>latest.json</c>, and rolling prerelease tags <c>channel-alpha</c> and
/// <c>channel-beta</c> carry the channel pointer.
/// </summary>
public static class UpdateDefaults
{
    public const string Repository = "codewise-ai/codewise";
    public const string ReleasesBaseUrl = "https://github.com/" + Repository + "/releases";
    public const string ReleasesUrlEnvironmentVariable = "CODEWISE_RELEASES_URL";

    public static readonly IReadOnlyList<string> Channels = ["stable", "beta", "alpha"];

    public static string ResolveReleasesBaseUrl(string? configured = null)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.TrimEnd('/');
        }

        var fromEnvironment = Environment.GetEnvironmentVariable(ReleasesUrlEnvironmentVariable);
        return string.IsNullOrWhiteSpace(fromEnvironment)
            ? ReleasesBaseUrl
            : fromEnvironment.TrimEnd('/');
    }

    public static string ManifestUrl(string releasesBaseUrl, string channel, string? version = null)
    {
        if (string.IsNullOrWhiteSpace(releasesBaseUrl))
        {
            throw new ArgumentException("A releases base URL is required.", nameof(releasesBaseUrl));
        }

        var normalizedBase = releasesBaseUrl.TrimEnd('/');
        if (!string.IsNullOrWhiteSpace(version))
        {
            return $"{normalizedBase}/download/v{version}/latest.json";
        }

        return channel switch
        {
            "stable" => $"{normalizedBase}/latest/download/latest.json",
            "beta" => $"{normalizedBase}/download/channel-beta/latest.json",
            "alpha" => $"{normalizedBase}/download/channel-alpha/latest.json",
            _ => throw new ArgumentException(
                $"Unknown channel '{channel}'. Expected one of: {string.Join(", ", Channels)}.",
                nameof(channel))
        };
    }

    public static void ValidateChannel(string channel)
    {
        if (!Channels.Contains(channel, StringComparer.Ordinal))
        {
            throw new ArgumentException(
                $"Unknown channel '{channel}'. Expected one of: {string.Join(", ", Channels)}.",
                nameof(channel));
        }
    }
}
