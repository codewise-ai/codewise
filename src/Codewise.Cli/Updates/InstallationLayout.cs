using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace Codewise.Cli.Updates;

/// <summary>Where and how the CLI was installed; written by the installer scripts.</summary>
public sealed record InstallMetadata(
    string Method,
    string Channel,
    string Version,
    string? PreviousVersion = null,
    string? InstalledAt = null);

/// <summary>
/// The script-install layout: <c>versions/{version}/</c> holds each extracted release and
/// <c>current</c> is a directory junction (Windows) or symlink (Unix) pointing at the active
/// version. Launchers resolve through <c>current</c>, so switching versions never touches a
/// running executable.
/// </summary>
public static class InstallationLayout
{
    public const string VersionsDirectoryName = "versions";
    public const string CurrentLinkName = "current";
    public const string MetadataFileName = "install.json";
    public const string BinDirectoryName = "bin";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static string? FindRoot(string? processPath)
    {
        if (string.IsNullOrWhiteSpace(processPath))
        {
            return null;
        }

        var directory = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(processPath))!);
        if (directory.Name.Equals(CurrentLinkName, StringComparison.OrdinalIgnoreCase))
        {
            return directory.Parent?.FullName;
        }

        if (directory.Parent?.Name.Equals(VersionsDirectoryName, StringComparison.OrdinalIgnoreCase) == true)
        {
            return directory.Parent.Parent?.FullName;
        }

        return null;
    }

    public static string VersionDirectory(string root, string version) =>
        Path.Combine(root, VersionsDirectoryName, version);

    public static string MetadataPath(string root) =>
        Path.Combine(root, MetadataFileName);

    public static InstallMetadata? ReadMetadata(string root)
    {
        var path = MetadataPath(root);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<InstallMetadata>(
                File.ReadAllText(path), SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static void WriteMetadata(string root, InstallMetadata metadata)
    {
        Directory.CreateDirectory(root);
        var path = MetadataPath(root);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(metadata, SerializerOptions));
        File.Move(temporary, path, overwrite: true);
    }

    public static void ActivateVersion(string root, string version)
    {
        var versionDirectory = VersionDirectory(root, version);
        if (!Directory.Exists(versionDirectory))
        {
            throw new DirectoryNotFoundException(
                $"The version directory '{versionDirectory}' does not exist.");
        }

        var currentPath = Path.Combine(root, CurrentLinkName);
        if (OperatingSystem.IsWindows())
        {
            ActivateWindows(root, currentPath, version);
        }
        else
        {
            ActivateUnix(root, currentPath, version);
        }
    }

    public static IReadOnlyList<string> ListVersions(string root)
    {
        var versionsRoot = Path.Combine(root, VersionsDirectoryName);
        if (!Directory.Exists(versionsRoot))
        {
            return [];
        }

        return Directory.GetDirectories(versionsRoot)
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrEmpty(name) && !name!.StartsWith('.'))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    public static void CleanupOldVersions(string root, string keepVersion, string? previousVersion)
    {
        var keep = new HashSet<string>(StringComparer.Ordinal) { keepVersion };
        if (!string.IsNullOrWhiteSpace(previousVersion))
        {
            keep.Add(previousVersion);
        }

        foreach (var version in ListVersions(root))
        {
            if (keep.Contains(version))
            {
                continue;
            }

            try
            {
                Directory.Delete(VersionDirectory(root, version), recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A running process may still hold the old executable; it is removed next time.
            }
        }
    }

    private static void ActivateWindows(string root, string currentPath, string version)
    {
        if (Directory.Exists(currentPath) || File.Exists(currentPath))
        {
            // rmdir removes a junction without following it into the target directory.
            var removed = RunProcess("cmd.exe", root, "/c", "rmdir", currentPath);
            if (!removed && Directory.Exists(currentPath))
            {
                throw new InvalidOperationException(
                    $"Could not replace the current link '{currentPath}'.");
            }
        }

        var targetPath = VersionDirectory(root, version);
        if (!RunProcess("cmd.exe", root, "/c", "mklink", "/J", currentPath, targetPath))
        {
            throw new InvalidOperationException(
                $"Could not create the current junction '{currentPath}' -> '{targetPath}'.");
        }
    }

    private static void ActivateUnix(string root, string currentPath, string version)
    {
        var relativeTarget = Path.Combine(VersionsDirectoryName, version);
        var temporaryLink = currentPath + ".new-" + Guid.NewGuid().ToString("N");
        Directory.CreateSymbolicLink(temporaryLink, relativeTarget);
        try
        {
            if (Directory.Exists(currentPath) || File.Exists(currentPath))
            {
                if (new DirectoryInfo(currentPath).LinkTarget is null)
                {
                    throw new InvalidOperationException(
                        $"The current path '{currentPath}' exists and is not a symlink.");
                }

                Directory.Delete(currentPath);
            }

            Directory.Move(temporaryLink, currentPath);
        }
        catch
        {
            if (Directory.Exists(temporaryLink))
            {
                Directory.Delete(temporaryLink);
            }

            throw;
        }
    }

    private static bool RunProcess(string fileName, string workingDirectory, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start '{fileName}'.");
        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0;
    }
}

/// <summary>Maps the running platform to the release RID used in manifests and assets.</summary>
public static class PlatformRid
{
    public static string Current
    {
        get
        {
            var os = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "win"
                : RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "osx"
                : RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "linux"
                : throw new PlatformNotSupportedException(
                    $"Unsupported operating system '{RuntimeInformation.OSDescription}'.");
            var architecture = RuntimeInformation.OSArchitecture switch
            {
                System.Runtime.InteropServices.Architecture.X64 => "x64",
                System.Runtime.InteropServices.Architecture.Arm64 => "arm64",
                _ => throw new PlatformNotSupportedException(
                    $"Unsupported architecture '{RuntimeInformation.OSArchitecture}'.")
            };
            return $"{os}-{architecture}";
        }
    }
}

/// <summary>Extracts a downloaded release archive (zip or tar.gz) into a directory.</summary>
public static class UpdateArchive
{
    public static void Extract(string archivePath, string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);
        var name = archivePath.ToLowerInvariant();
        if (name.EndsWith(".zip", StringComparison.Ordinal))
        {
            System.IO.Compression.ZipFile.ExtractToDirectory(
                archivePath, destinationDirectory, overwriteFiles: true);
            return;
        }

        if (name.EndsWith(".tar.gz", StringComparison.Ordinal)
            || name.EndsWith(".tgz", StringComparison.Ordinal))
        {
            System.Formats.Tar.TarFile.ExtractToDirectory(
                archivePath, destinationDirectory, overwriteFiles: true);
            return;
        }

        throw new InvalidOperationException(
            $"Unsupported release archive format: '{Path.GetFileName(archivePath)}'.");
    }

    public static string ComputeSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}

/// <summary>Applies a downloaded release into an installation root.</summary>
public sealed class UpdateApplier(HttpClient httpClient)
{
    public async Task ApplyAsync(
        string installRoot,
        string channel,
        UpdateManifest manifest,
        InstallMetadata metadata,
        CancellationToken cancellationToken)
    {
        var rid = PlatformRid.Current;
        if (!manifest.Assets.TryGetValue(rid, out var asset))
        {
            throw new InvalidOperationException(
                $"Release '{manifest.Version}' has no asset for '{rid}'.");
        }

        var stagingRoot = Path.Combine(
            Path.GetTempPath(), "codewise-update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stagingRoot);
        try
        {
            var archiveName = string.IsNullOrWhiteSpace(asset.File)
                ? "codewise-" + rid
                : Path.GetFileName(asset.File);
            var archivePath = Path.Combine(stagingRoot, archiveName);
            using (var response = await httpClient.GetAsync(asset.Url, cancellationToken))
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"Could not download '{asset.Url}' (HTTP {(int)response.StatusCode}).");
                }

                await using var target = File.Create(archivePath);
                await response.Content.CopyToAsync(target, cancellationToken);
            }

            var actualSha256 = UpdateArchive.ComputeSha256(archivePath);
            if (!string.Equals(actualSha256, asset.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Checksum mismatch for '{asset.File}': expected {asset.Sha256}, got {actualSha256}.");
            }

            var extracted = Path.Combine(stagingRoot, "extracted");
            UpdateArchive.Extract(archivePath, extracted);
            if (!File.Exists(Path.Combine(extracted, "Codewise.Cli.exe"))
                && !File.Exists(Path.Combine(extracted, "Codewise.Cli")))
            {
                throw new InvalidOperationException(
                    "The release archive does not contain the Codewise.Cli executable.");
            }

            var versionsRoot = Path.Combine(installRoot, InstallationLayout.VersionsDirectoryName);
            Directory.CreateDirectory(versionsRoot);
            var targetVersionDirectory = InstallationLayout.VersionDirectory(
                installRoot, manifest.Version);
            if (Directory.Exists(targetVersionDirectory))
            {
                Directory.Delete(targetVersionDirectory, recursive: true);
            }

            Directory.Move(extracted, targetVersionDirectory);
            InstallationLayout.ActivateVersion(installRoot, manifest.Version);
            InstallationLayout.WriteMetadata(installRoot, new InstallMetadata(
                Method: metadata.Method,
                Channel: channel,
                Version: manifest.Version,
                PreviousVersion: metadata.Version,
                InstalledAt: DateTimeOffset.UtcNow.ToString("o")));
            InstallationLayout.CleanupOldVersions(installRoot, manifest.Version, metadata.Version);
        }
        finally
        {
            try
            {
                Directory.Delete(stagingRoot, recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Temporary cleanup is best effort.
            }
        }
    }
}
