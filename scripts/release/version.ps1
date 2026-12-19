[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('alpha', 'beta', 'stable')]
    [string]$Channel,

    [string]$Tag,
    [string]$Version,
    [string]$BaseVersion,
    [string]$BuildNumber = '0'
)

$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $BaseVersion) {
    $props = Get-Content -Raw (Join-Path $repoRoot 'Directory.Build.props')
    if ($props -match '<VersionPrefix[^>]*>\s*([^<]+?)\s*</VersionPrefix>') {
        $BaseVersion = $Matches[1]
    }
    else {
        throw 'Directory.Build.props does not define VersionPrefix.'
    }
}

if ($Version) {
    $resolvedVersion = $Version.Trim()
    if ($resolvedVersion.StartsWith('v') -or $resolvedVersion.StartsWith('V')) {
        $resolvedVersion = $resolvedVersion.Substring(1)
    }
}
elseif ($Tag) {
    $resolvedVersion = $Tag.Trim()
    if ($resolvedVersion.StartsWith('v') -or $resolvedVersion.StartsWith('V')) {
        $resolvedVersion = $resolvedVersion.Substring(1)
    }
}
elseif ($Channel -eq 'stable') {
    $resolvedVersion = $BaseVersion
}
else {
    $resolvedVersion = "$BaseVersion-$Channel.$BuildNumber"
}

$semverPattern = '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$'
if ($resolvedVersion -notmatch $semverPattern) {
    throw "'$resolvedVersion' is not a valid semantic version."
}

$hasPrerelease = $resolvedVersion.Contains('-')
if ($Channel -eq 'stable' -and $hasPrerelease) {
    throw "Stable releases cannot use a prerelease version: '$resolvedVersion'."
}
if ($Channel -ne 'stable' -and -not $hasPrerelease) {
    throw "$Channel releases must use a prerelease version: '$resolvedVersion'."
}

$tagValue = "v$resolvedVersion"
$prerelease = $Channel -ne 'stable'

if ($env:GITHUB_OUTPUT) {
    Add-Content -Path $env:GITHUB_OUTPUT -Value "channel=$Channel"
    Add-Content -Path $env:GITHUB_OUTPUT -Value "version=$resolvedVersion"
    Add-Content -Path $env:GITHUB_OUTPUT -Value "tag=$tagValue"
    Add-Content -Path $env:GITHUB_OUTPUT -Value "prerelease=$($prerelease.ToString().ToLowerInvariant())"
}
else {
    [ordered]@{
        channel    = $Channel
        version    = $resolvedVersion
        tag        = $tagValue
        prerelease = $prerelease
    } | ConvertTo-Json -Compress
}
