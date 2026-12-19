[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Version,

    [Parameter(Mandatory)]
    [ValidateSet('alpha', 'beta', 'stable')]
    [string]$Channel,

    [Parameter(Mandatory)]
    [string]$ArtifactsDir,

    [string]$Repository = 'codewise-ai/codewise',
    [string]$Tag,
    [string]$PublishedAt
)

$ErrorActionPreference = 'Stop'

$artifactsPath = (Resolve-Path $ArtifactsDir).Path
if (-not $Tag) {
    $Tag = "v$Version"
}
if (-not $PublishedAt) {
    $PublishedAt = [DateTimeOffset]::UtcNow.ToString('o')
}

$downloadBase = "https://github.com/$Repository/releases/download/$Tag"
$assetRids = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'osx-arm64', 'osx-x64')

$files = Get-ChildItem -LiteralPath $artifactsPath -File |
    Where-Object {
        $_.Name -like 'codewise-*' -and
        $_.Name -notin @('checksums.txt', 'latest.json')
    } |
    Sort-Object Name

$assets = [ordered]@{}
$checksums = [System.Collections.Generic.List[string]]::new()
foreach ($file in $files) {
    $sha256 = (Get-FileHash -Algorithm SHA256 -Path $file.FullName).Hash.ToLowerInvariant()
    $checksums.Add("$sha256  $($file.Name)")

    $rid = $null
    foreach ($candidate in $assetRids) {
        if ($file.Name -like "*-$candidate.*") {
            $rid = $candidate
            break
        }
    }
    if (-not $rid) {
        throw "Cannot derive a runtime identifier from '$($file.Name)'."
    }

    $assets[$rid] = [ordered]@{
        file   = $file.Name
        url    = "$downloadBase/$($file.Name)"
        sha256 = $sha256
    }
}

if ($assets.Count -eq 0) {
    throw "No Codewise release artifacts were found in '$artifactsPath'."
}

$checksums | Set-Content -LiteralPath (Join-Path $artifactsPath 'checksums.txt') -Encoding utf8NoBOM

$manifest = [ordered]@{
    channel     = $Channel
    version     = $Version
    publishedAt = $PublishedAt
    assets      = $assets
}
$manifest | ConvertTo-Json -Depth 6 |
    Set-Content -LiteralPath (Join-Path $artifactsPath 'latest.json') -Encoding utf8NoBOM

Write-Output "Wrote latest.json for $Channel $Version with $($assets.Count) asset(s)."
