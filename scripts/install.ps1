[CmdletBinding()]
param(
    [string]$Version,
    [ValidateSet('stable', 'beta', 'alpha')]
    [string]$Channel = 'stable',
    [string]$InstallDir,
    [switch]$NoPath,
    [switch]$DryRun,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

if ($PSVersionTable.PSVersion.Major -lt 6) {
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    }
    catch {
        # Keep the platform default when TLS 1.2 is not selectable.
    }
}

function Write-Utf8NoBom([string]$Path, [string]$Content) {
    $encoding = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, $Content, $encoding)
}

if (-not $InstallDir) {
    $InstallDir = Join-Path $env:LOCALAPPDATA 'Programs\Codewise'
}
$InstallDir = [System.IO.Path]::GetFullPath($InstallDir)
$releasesBase = if ($env:CODEWISE_RELEASES_URL) {
    $env:CODEWISE_RELEASES_URL.TrimEnd('/')
} else {
    'https://github.com/codewise-ai/codewise/releases'
}
$headers = @{ 'User-Agent' = 'Codewise.Installer' }
if ($env:GITHUB_TOKEN) {
    $headers['Authorization'] = "Bearer $($env:GITHUB_TOKEN)"
}

function Get-ReleaseManifestUrl {
    param([string]$BaseUrl, [string]$ReleaseChannel, [string]$RequestedVersion)
    $normalizedBase = $BaseUrl.TrimEnd('/')
    if ($RequestedVersion) {
        return "$normalizedBase/download/v$RequestedVersion/latest.json"
    }
    switch ($ReleaseChannel) {
        'stable' { return "$normalizedBase/latest/download/latest.json" }
        'beta' { return "$normalizedBase/download/channel-beta/latest.json" }
        'alpha' { return "$normalizedBase/download/channel-alpha/latest.json" }
    }
}

function Get-PlatformRid {
    $architecture = $env:PROCESSOR_ARCHITECTURE
    if ($architecture -eq 'ARM64') {
        return 'win-arm64'
    }
    if ($architecture -in @('AMD64', 'x86')) {
        return 'win-x64'
    }
    throw "Unsupported Windows architecture '$architecture'."
}

if ($Version) {
    $Version = $Version.Trim()
    if ($Version.StartsWith('v') -or $Version.StartsWith('V')) {
        $Version = $Version.Substring(1)
    }
}

$rid = Get-PlatformRid
$manifestUrl = Get-ReleaseManifestUrl -BaseUrl $releasesBase -ReleaseChannel $Channel -RequestedVersion $Version
Write-Host "Reading release manifest from $manifestUrl"
$manifest = Invoke-RestMethod -Uri $manifestUrl -Headers $headers
if (-not $manifest.version -or -not $manifest.assets) {
    throw 'The update manifest is malformed.'
}

$assetProperty = $manifest.assets.PSObject.Properties[$rid]
if (-not $assetProperty) {
    throw "Release '$($manifest.version)' has no asset for '$rid'."
}
$asset = $assetProperty.Value
$targetVersion = [string]$manifest.version

$versionsRoot = Join-Path $InstallDir 'versions'
$targetDir = Join-Path $versionsRoot $targetVersion
$currentLink = Join-Path $InstallDir 'current'
$binDir = Join-Path $InstallDir 'bin'
$shimPath = Join-Path $binDir 'codewise.cmd'
$metadataPath = Join-Path $InstallDir 'install.json'

$previousVersion = $null
if (Test-Path -LiteralPath $metadataPath) {
    try {
        $previousVersion = (Get-Content -Raw -LiteralPath $metadataPath | ConvertFrom-Json).version
    }
    catch {
        $previousVersion = $null
    }
}

if ($DryRun) {
    Write-Host "Dry run: would install Codewise $targetVersion ($($manifest.channel)) for $rid"
    Write-Host "  archive: $($asset.url)"
    Write-Host "  sha256:  $($asset.sha256)"
    Write-Host "  target:  $targetDir"
    Write-Host "  link:    $currentLink"
    exit 0
}

$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("codewise-install-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $tempRoot | Out-Null
try {
    $archivePath = Join-Path $tempRoot ([System.IO.Path]::GetFileName([string]$asset.file))
    Write-Host "Downloading $($asset.file)..."
    Invoke-WebRequest -Uri $asset.url -Headers $headers -OutFile $archivePath

    $actualSha256 = (Get-FileHash -Algorithm SHA256 -Path $archivePath).Hash.ToLowerInvariant()
    if ($actualSha256 -ne ([string]$asset.sha256).ToLowerInvariant()) {
        throw "Checksum mismatch for '$($asset.file)': expected $($asset.sha256), got $actualSha256."
    }

    New-Item -ItemType Directory -Force -Path $versionsRoot | Out-Null
    $skipExtract = (Test-Path -LiteralPath $targetDir) -and -not $Force
    if ($skipExtract) {
        Write-Host "Version $targetVersion is already present; activating it."
    }
    else {
        if (Test-Path -LiteralPath $targetDir) {
            Remove-Item -LiteralPath $targetDir -Recurse -Force
        }
        $staging = Join-Path $versionsRoot ('.staging-' + [guid]::NewGuid().ToString('N'))
        try {
            Expand-Archive -LiteralPath $archivePath -DestinationPath $staging -Force
            if (-not ((Test-Path (Join-Path $staging 'Codewise.Cli.exe')) -or
                      (Test-Path (Join-Path $staging 'Codewise.Cli')))) {
                throw 'The release archive does not contain the Codewise.Cli executable.'
            }
            Get-ChildItem -LiteralPath $staging -Recurse -File |
                Unblock-File -ErrorAction SilentlyContinue
            Move-Item -LiteralPath $staging -Destination $targetDir
        }
        finally {
            if (Test-Path -LiteralPath $staging) {
                Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
            }
        }
    }

    if (Test-Path -LiteralPath $currentLink) {
        & cmd.exe /c rmdir "$currentLink" | Out-Null
        if (Test-Path -LiteralPath $currentLink) {
            Remove-Item -LiteralPath $currentLink -Recurse -Force
        }
    }
    & cmd.exe /c mklink /J "$currentLink" "$targetDir" | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Could not create the current junction '$currentLink'."
    }

    New-Item -ItemType Directory -Force -Path $binDir | Out-Null
    $shim = "@echo off`r`n`"%~dp0..\current\Codewise.Cli.exe`" %*`r`n"
    Set-Content -LiteralPath $shimPath -Value $shim -Encoding ASCII

    $metadata = [ordered]@{
        method          = 'script'
        channel         = [string]$manifest.channel
        version         = $targetVersion
        previousVersion = $previousVersion
        installedAt     = [DateTimeOffset]::UtcNow.ToString('o')
    }
    Write-Utf8NoBom -Path $metadataPath -Content ($metadata | ConvertTo-Json)

    if (-not $NoPath) {
        $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
        $entries = @()
        if ($userPath) {
            $entries = @($userPath -split ';' | Where-Object { $_ })
        }
        if ($entries -notcontains $binDir) {
            $newPath = (($entries + $binDir) -join ';')
            [Environment]::SetEnvironmentVariable('Path', $newPath, 'User')
            $env:Path = "$env:Path;$binDir"
            Write-Host "Added '$binDir' to the user PATH. Open a new terminal to use 'codewise'."
        }
    }

    foreach ($dir in Get-ChildItem -LiteralPath $versionsRoot -Directory -ErrorAction SilentlyContinue) {
        if ($dir.Name -like '.*' -or $dir.Name -eq $targetVersion -or $dir.Name -eq $previousVersion) {
            continue
        }
        try {
            Remove-Item -LiteralPath $dir.FullName -Recurse -Force -ErrorAction Stop
        }
        catch {
            # Older versions still in use are cleaned up on a later install.
        }
    }

    Write-Host "Installed Codewise $targetVersion ($($manifest.channel)) in '$InstallDir'."
    Write-Host "Run 'codewise --version' or 'codewise run <project-directory>'."
}
finally {
    Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction SilentlyContinue
}
