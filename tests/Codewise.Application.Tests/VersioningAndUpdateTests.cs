using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Codewise.Cli.Updates;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class VersioningAndUpdateTests
{
    [TestMethod]
    public void SemanticVersion_OrdersPrereleasesBeforeStable()
    {
        var ordered = new[]
        {
            "0.2.0-alpha.1",
            "0.2.0-alpha.2",
            "0.2.0-alpha.10",
            "0.2.0-beta.1",
            "0.2.0-rc.1",
            "0.2.0",
            "0.2.1",
            "0.10.0"
        }.Select(SemanticVersion.Parse).ToArray();

        for (var index = 1; index < ordered.Length; index++)
        {
            Assert.IsTrue(
                ordered[index - 1].CompareTo(ordered[index]) < 0,
                $"Expected {ordered[index - 1]} < {ordered[index]}.");
        }
    }

    [TestMethod]
    public void SemanticVersion_IgnoresBuildMetadataAndAcceptsVPrefix()
    {
        var tagged = SemanticVersion.Parse("v0.2.0-beta.1");
        var built = SemanticVersion.Parse("0.2.0-beta.1+abc1234");

        Assert.AreEqual(0, tagged.CompareTo(built));
        Assert.AreEqual("0.2.0-beta.1", tagged.ToString());
        Assert.AreEqual("0.2.0-beta.1+abc1234", built.ToString());
        Assert.IsTrue(tagged.IsPrerelease);
    }

    [TestMethod]
    public void VersionInfo_ShortFormatDropsBuildMetadata()
    {
        Assert.IsFalse(VersionInfo.Short.Contains('+'));
        Assert.AreEqual(VersionInfo.CurrentVersion.ToString(), VersionInfo.Short);
        Assert.AreEqual(VersionInfo.Short, VersionInfo.Format(false));
        Assert.AreEqual(VersionInfo.Current, VersionInfo.Format(true));
    }

    [TestMethod]
    public void SemanticVersion_RejectsMalformedVersions()
    {
        Assert.IsFalse(SemanticVersion.TryParse("1.2", out _));
        Assert.IsFalse(SemanticVersion.TryParse("01.2.3", out _));
        Assert.IsFalse(SemanticVersion.TryParse("1.2.3-", out _));
        Assert.IsFalse(SemanticVersion.TryParse("1.2.3-01", out _));
    }

    [TestMethod]
    public void ManifestUrls_FollowChannelAndPinnedVersionConventions()
    {
        const string baseUrl = "https://github.com/codewise-ai/codewise/releases";

        Assert.AreEqual(
            baseUrl + "/latest/download/latest.json",
            UpdateDefaults.ManifestUrl(baseUrl, "stable"));
        Assert.AreEqual(
            baseUrl + "/download/channel-beta/latest.json",
            UpdateDefaults.ManifestUrl(baseUrl, "beta"));
        Assert.AreEqual(
            baseUrl + "/download/channel-alpha/latest.json",
            UpdateDefaults.ManifestUrl(baseUrl, "alpha"));
        Assert.AreEqual(
            baseUrl + "/download/v0.2.0-beta.1/latest.json",
            UpdateDefaults.ManifestUrl(baseUrl, "stable", "0.2.0-beta.1"));
    }

    [TestMethod]
    public void UpdateManifest_RoundTripsThroughJson()
    {
        var manifest = new UpdateManifest(
            "beta",
            "0.2.0-beta.1",
            "2026-12-20T00:00:00.0000000+00:00",
            new Dictionary<string, UpdateAsset>
            {
                ["win-x64"] = new("codewise-0.2.0-beta.1-win-x64.zip", "https://example.test/win.zip", "ABC123"),
                ["linux-x64"] = new("codewise-0.2.0-beta.1-linux-x64.tar.gz", "https://example.test/linux.tar.gz", "DEF456")
            });

        var parsed = UpdateManifest.Parse(manifest.ToJson());

        Assert.AreEqual("beta", parsed.Channel);
        Assert.AreEqual("0.2.0-beta.1", parsed.Version);
        Assert.AreEqual(2, parsed.Assets.Count);
        Assert.AreEqual("https://example.test/win.zip", parsed.Assets["win-x64"].Url);
        Assert.AreEqual("ABC123", parsed.Assets["win-x64"].Sha256);
    }

    [TestMethod]
    public void UpdateCommand_ParsesCheckChannelAndVersionOptions()
    {
        var options = UpdateCommand.Parse(
            ["update", "--check", "--channel", "beta", "--version", "v0.2.0-beta.1"]);

        Assert.IsTrue(options.CheckOnly);
        Assert.AreEqual("beta", options.Channel);
        Assert.AreEqual("0.2.0-beta.1", options.Version);
    }

    [TestMethod]
    public void UpdateCommand_RejectsUnknownChannelAndOptions()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => UpdateCommand.Parse(["update", "--channel", "nightly"]));
        Assert.ThrowsExactly<ArgumentException>(
            () => UpdateCommand.Parse(["update", "--nope"]));
        Assert.ThrowsExactly<ArgumentException>(
            () => UpdateCommand.Parse(["update", "--version"]));
    }

    [TestMethod]
    public void InstallationLayout_FindsRootFromCurrentAndVersionPaths()
    {
        var root = Path.Combine(Path.GetTempPath(), "cw-root");
        Assert.AreEqual(
            root,
            InstallationLayout.FindRoot(Path.Combine(root, "current", "Codewise.Cli.exe")));
        Assert.AreEqual(
            root,
            InstallationLayout.FindRoot(Path.Combine(root, "versions", "0.1.0", "Codewise.Cli.exe")));
        Assert.IsNull(InstallationLayout.FindRoot(Path.Combine(root, "Codewise.Cli.exe")));
    }

    [TestMethod]
    public async Task UpdateApplier_DownloadsVerifiesExtractsAndSwitchesCurrent()
    {
        using var workspace = new TempRoot();
        var root = workspace.Root;
        Directory.CreateDirectory(InstallationLayout.VersionDirectory(root, "0.1.0"));
        File.WriteAllText(
            Path.Combine(InstallationLayout.VersionDirectory(root, "0.1.0"), "Codewise.Cli.exe"),
            "old");
        InstallationLayout.ActivateVersion(root, "0.1.0");
        InstallationLayout.WriteMetadata(root, new InstallMetadata("script", "stable", "0.1.0"));

        var archivePath = Path.Combine(root, "payload.zip");
        using (var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("Codewise.Cli.exe");
            await using var stream = entry.Open();
            await stream.WriteAsync(Encoding.UTF8.GetBytes("new"));
        }

        var archiveBytes = await File.ReadAllBytesAsync(archivePath);
        var sha256 = Convert.ToHexString(SHA256.HashData(archiveBytes)).ToLowerInvariant();
        File.Delete(archivePath);
        var manifest = new UpdateManifest(
            "stable",
            "0.2.0",
            null,
            new Dictionary<string, UpdateAsset>
            {
                [PlatformRid.Current] = new(
                    "codewise-0.2.0-" + PlatformRid.Current + ".zip",
                    "https://example.test/codewise.zip",
                    sha256)
            });

        using var httpClient = new HttpClient(new StaticResponseHandler(archiveBytes));
        var applier = new UpdateApplier(httpClient);
        await applier.ApplyAsync(
            root,
            "stable",
            manifest,
            new InstallMetadata("script", "stable", "0.1.0"),
            CancellationToken.None);

        Assert.AreEqual(
            "new",
            await File.ReadAllTextAsync(Path.Combine(root, "current", "Codewise.Cli.exe")));
        var metadata = InstallationLayout.ReadMetadata(root);
        Assert.AreEqual("0.2.0", metadata?.Version);
        Assert.AreEqual("0.1.0", metadata?.PreviousVersion);
        Assert.IsTrue(Directory.Exists(InstallationLayout.VersionDirectory(root, "0.1.0")));
    }

    [TestMethod]
    public async Task UpdateApplier_RejectsChecksumMismatch()
    {
        using var workspace = new TempRoot();
        var root = workspace.Root;
        Directory.CreateDirectory(InstallationLayout.VersionDirectory(root, "0.1.0"));
        InstallationLayout.WriteMetadata(root, new InstallMetadata("script", "stable", "0.1.0"));
        var manifest = new UpdateManifest(
            "stable",
            "0.2.0",
            null,
            new Dictionary<string, UpdateAsset>
            {
                [PlatformRid.Current] = new(
                    "codewise.zip", "https://example.test/codewise.zip", "0000")
            });

        using var httpClient = new HttpClient(new StaticResponseHandler([1, 2, 3]));
        var applier = new UpdateApplier(httpClient);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => applier.ApplyAsync(
                root,
                "stable",
                manifest,
                new InstallMetadata("script", "stable", "0.1.0"),
                CancellationToken.None));

        StringAssert.Contains(exception.Message, "Checksum mismatch");
        Assert.IsFalse(Directory.Exists(InstallationLayout.VersionDirectory(root, "0.2.0")));
    }

    private sealed class StaticResponseHandler(byte[] payload) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(payload)
            });
    }

    private sealed class TempRoot : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(), "codewise-update-tests-" + Guid.NewGuid().ToString("N"));

        public TempRoot() => Directory.CreateDirectory(Root);

        public void Dispose()
        {
            var current = Path.Combine(Root, InstallationLayout.CurrentLinkName);
            if (OperatingSystem.IsWindows() && Directory.Exists(current))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    "cmd.exe", $"/c rmdir \"{current}\"")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                })?.WaitForExit();
            }

            try
            {
                if (Directory.Exists(Root))
                {
                    Directory.Delete(Root, recursive: true);
                }
            }
            catch (IOException)
            {
                // Best-effort cleanup for temporary test folders.
            }
        }
    }
}
