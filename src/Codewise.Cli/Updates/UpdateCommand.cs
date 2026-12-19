namespace Codewise.Cli.Updates;

/// <summary>
/// The <c>codewise update</c> command: checks the configured channel manifest, compares
/// SemVer versions, downloads and verifies the release archive, extracts it into the
/// versioned install layout, and switches the <c>current</c> link.
/// </summary>
public static class UpdateCommand
{
    public sealed record UpdateOptions(
        bool CheckOnly,
        string? Channel,
        string? Version,
        bool Help);

    public static async Task<int> RunAsync(
        string[] args,
        CancellationToken cancellationToken = default)
    {
        UpdateOptions options;
        try
        {
            options = Parse(args);
        }
        catch (ArgumentException exception)
        {
            Console.Error.WriteLine(exception.Message);
            PrintUsage();
            return 1;
        }

        if (options.Help)
        {
            PrintUsage();
            return 0;
        }

        try
        {
            return await ExecuteAsync(options, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or InvalidOperationException
            or ArgumentException
            or HttpRequestException
            or TaskCanceledException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    public static UpdateOptions Parse(string[] args)
    {
        var checkOnly = false;
        var help = false;
        string? channel = null;
        string? version = null;
        for (var index = 1; index < args.Length; index++)
        {
            var argument = args[index];
            switch (argument)
            {
                case "--check":
                    checkOnly = true;
                    break;
                case "--help" or "-h":
                    help = true;
                    break;
                case "--channel":
                    channel = ReadValue(args, ref index, argument);
                    UpdateDefaults.ValidateChannel(channel);
                    break;
                case "--version":
                    version = NormalizeVersion(ReadValue(args, ref index, argument));
                    break;
                default:
                    throw new ArgumentException($"Unknown update option '{argument}'.");
            }
        }

        return new UpdateOptions(checkOnly, channel, version, help);
    }

    private static async Task<int> ExecuteAsync(
        UpdateOptions options,
        CancellationToken cancellationToken)
    {
        var installRoot = InstallationLayout.FindRoot(Environment.ProcessPath);
        var metadata = installRoot is null ? null : InstallationLayout.ReadMetadata(installRoot);
        var channel = options.Channel ?? metadata?.Channel ?? "stable";
        UpdateDefaults.ValidateChannel(channel);
        var currentVersion = ResolveCurrentVersion(metadata?.Version);
        var releasesBaseUrl = UpdateDefaults.ResolveReleasesBaseUrl();

        using var httpClient = CreateHttpClient();
        var feed = new HttpUpdateFeed(httpClient);
        var manifest = await feed.GetManifestAsync(
            releasesBaseUrl, channel, options.Version, cancellationToken);
        var targetVersion = SemanticVersion.Parse(manifest.Version);

        if (options.CheckOnly)
        {
            PrintCheck(currentVersion, targetVersion, manifest, channel, options.Version);
            return 0;
        }

        if (metadata is null
            || installRoot is null
            || !string.Equals(metadata.Method, "script", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine(
                "Codewise is not installed by the install script (or install.json is missing). "
                + "Update it with the same method you installed it: re-run the installer, or use "
                + "your package manager. 'codewise update --check' still compares versions.");
            return 1;
        }

        if (options.Version is null && targetVersion.CompareTo(currentVersion) <= 0)
        {
            Console.WriteLine($"{VersionInfo.ProductName} {currentVersion} is up to date (latest: {targetVersion}).");
            return 0;
        }

        if (targetVersion.Equals(currentVersion) && metadata.Version == manifest.Version)
        {
            Console.WriteLine($"{VersionInfo.ProductName} {manifest.Version} is already installed.");
            return 0;
        }

        Console.WriteLine($"Updating {VersionInfo.ProductName} {currentVersion} -> {targetVersion} ({channel})...");
        var applier = new UpdateApplier(httpClient);
        await applier.ApplyAsync(installRoot, channel, manifest, metadata, cancellationToken);
        Console.WriteLine(
            $"Updated {VersionInfo.ProductName} to {manifest.Version}. "
            + "Restart any running Codewise processes to use the new version.");
        return 0;
    }

    private static void PrintCheck(
        SemanticVersion current,
        SemanticVersion target,
        UpdateManifest manifest,
        string channel,
        string? requestedVersion)
    {
        Console.WriteLine($"{VersionInfo.ProductName} current: {current} (channel: {channel})");
        Console.WriteLine($"Latest {manifest.Channel}: {target}");
        var comparison = target.CompareTo(current);
        if (comparison > 0)
        {
            Console.WriteLine("Update available: run 'codewise update'.");
        }
        else if (comparison == 0)
        {
            Console.WriteLine("You are up to date.");
        }
        else
        {
            Console.WriteLine(
                requestedVersion is null
                    ? "You are on a newer version than the channel manifest."
                    : $"Requested version {target} is older than the installed {current}.");
        }
    }

    private static SemanticVersion ResolveCurrentVersion(string? installedVersion)
    {
        if (!string.IsNullOrWhiteSpace(installedVersion)
            && SemanticVersion.TryParse(installedVersion, out var parsed)
            && parsed is not null)
        {
            return parsed;
        }

        return VersionInfo.CurrentVersion;
    }

    private static string NormalizeVersion(string value)
    {
        if (!SemanticVersion.TryParse(value, out var parsed) || parsed is null)
        {
            throw new ArgumentException($"'{value}' is not a valid semantic version.");
        }

        return parsed.ToString();
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ArgumentException($"Option '{option}' requires a value.");
        }

        index++;
        return args[index];
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"{VersionInfo.ProductName}.Cli/{VersionInfo.Current}");
        return client;
    }

    public static void PrintUsage()
    {
        Console.WriteLine("Usage: codewise update [--check] [--channel stable|beta|alpha] [--version <semver>]");
        Console.WriteLine("  --check    Compare the installed version with the channel manifest without changing anything.");
        Console.WriteLine("  --channel  Release channel to follow (default: the installed channel, else stable).");
        Console.WriteLine("  --version  Install a specific version instead of the channel latest.");
    }
}
