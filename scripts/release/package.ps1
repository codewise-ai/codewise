[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Version,

    [Parameter(Mandatory)]
    [string]$Rid,

    [Parameter(Mandatory)]
    [string]$PublishDir,

    [Parameter(Mandatory)]
    [string]$OutputDir
)

$ErrorActionPreference = 'Stop'

$publishPath = (Resolve-Path $PublishDir).Path
$outputPath = [System.IO.Path]::GetFullPath($OutputDir)
New-Item -ItemType Directory -Force -Path $outputPath | Out-Null

$extension = if ($Rid.StartsWith('win-')) { 'zip' } else { 'tar.gz' }
$fileName = "codewise-$Version-$Rid.$extension"
$archivePath = Join-Path $outputPath $fileName
if (Test-Path -LiteralPath $archivePath) {
    Remove-Item -LiteralPath $archivePath -Force
}

$staging = Join-Path ([System.IO.Path]::GetTempPath()) ("codewise-package-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $staging | Out-Null
try {
    Get-ChildItem -LiteralPath $publishPath -Force | Copy-Item -Destination $staging -Recurse -Force
    if ($extension -eq 'zip') {
        Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $archivePath -Force
    }
    else {
        & tar -czf $archivePath -C $staging .
        if ($LASTEXITCODE -ne 0) {
            throw "tar failed with exit code $LASTEXITCODE while packaging '$Rid'."
        }
    }
}
finally {
    Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Output $archivePath
