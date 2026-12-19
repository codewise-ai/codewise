namespace Codewise.Cli.Updates;

/// <summary>Reads the update manifest for a channel or a pinned version.</summary>
public interface IUpdateFeed
{
    Task<UpdateManifest> GetManifestAsync(
        string releasesBaseUrl,
        string channel,
        string? requestedVersion,
        CancellationToken cancellationToken);
}

/// <summary>Fetches latest.json over HTTP from the release URL conventions.</summary>
public sealed class HttpUpdateFeed(HttpClient httpClient) : IUpdateFeed
{
    public async Task<UpdateManifest> GetManifestAsync(
        string releasesBaseUrl,
        string channel,
        string? requestedVersion,
        CancellationToken cancellationToken)
    {
        var url = UpdateDefaults.ManifestUrl(releasesBaseUrl, channel, requestedVersion);
        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Could not read the update manifest from '{url}' (HTTP {(int)response.StatusCode}).");
        }

        return UpdateManifest.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
