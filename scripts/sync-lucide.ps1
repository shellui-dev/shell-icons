<#
.SYNOPSIS
    Refresh the vendored Lucide icon catalog at the version pinned in LUCIDE_VERSION.txt.

.DESCRIPTION
    Downloads the Lucide GitHub source archive for the pinned tag and copies the
    `icons/` directory into `catalog/lucide/icons/`, and the tag groups the icon
    metadata refers to (`$group:…`) into `catalog/lucide/groups/`. Idempotent: safe to re-run.

    An icon the new version no longer has moves to `catalog/retired/icons/`, so apps that use it keep
    working with a warning until our next major version. Renamed icons don't: Lucide lists the old
    name as an alias of the new icon.

.PARAMETER Drop
    Icons to delete instead of retiring, for logos Lucide removed for trademark reasons.

.EXAMPLE
    ./scripts/sync-lucide.ps1
    ./scripts/sync-lucide.ps1 -Version 0.480.0
    ./scripts/sync-lucide.ps1 -Version 2.0.0 -Drop github,slack
#>
[CmdletBinding()]
param(
    [string]$Version,
    [string[]]$Drop = @()
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$versionFile = Join-Path $repoRoot 'LUCIDE_VERSION.txt'
$catalogDir = Join-Path $repoRoot 'catalog\lucide'
$iconsDir = Join-Path $catalogDir 'icons'
$groupsDir = Join-Path $catalogDir 'groups'
$retiredDir = Join-Path $repoRoot 'catalog\retired\icons'

if (-not $Version) {
    if (-not (Test-Path $versionFile)) {
        throw "LUCIDE_VERSION.txt not found at $versionFile"
    }
    $Version = (Get-Content $versionFile -Raw).Trim()
}

Write-Host "Syncing Lucide $Version -> $iconsDir" -ForegroundColor Cyan

$tmp = Join-Path ([System.IO.Path]::GetTempPath()) "lucide-$Version-$([Guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $tmp -Force | Out-Null

try {
    $archiveUrl = "https://github.com/lucide-icons/lucide/archive/refs/tags/$Version.zip"
    $zipPath = Join-Path $tmp 'lucide.zip'

    Write-Host "  Downloading $archiveUrl"
    Invoke-WebRequest -Uri $archiveUrl -OutFile $zipPath -UseBasicParsing

    # Only icons/ and groups/: unpacking the whole repository (Lucide's website included) takes minutes.
    # Lucide 1.x metadata pulls shared tags from groups/ ("$group:check"); older tags have none.
    Write-Host "  Extracting icons/ and groups/"
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $icons = @($zip.Entries | Where-Object { $_.FullName -match '^[^/]+/icons/[^/]+\.(svg|json)$' })
        $groups = @($zip.Entries | Where-Object { $_.FullName -match '^[^/]+/groups/[^/]+\.json$' })
        if (-not $icons) { throw "The archive has no 'icons' directory: $archiveUrl" }

        # Kept aside to find the icons the new version doesn't have.
        $previousDir = Join-Path $tmp 'previous'
        if (Test-Path $iconsDir) { Move-Item $iconsDir $previousDir }

        foreach ($set in @(@{ Dir = $iconsDir; Entries = $icons }, @{ Dir = $groupsDir; Entries = $groups })) {
            if (Test-Path $set.Dir) { Remove-Item $set.Dir -Recurse -Force }
            if (-not $set.Entries) { continue }
            New-Item -ItemType Directory -Path $set.Dir -Force | Out-Null
            foreach ($entry in $set.Entries) {
                [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $set.Dir $entry.Name))
            }
        }
    }
    finally { $zip.Dispose() }

    # Every id that still works: the icons, and the former names their metadata lists.
    $known = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    foreach ($file in [System.IO.Directory]::GetFiles($iconsDir, '*.json')) {
        [void]$known.Add([System.IO.Path]::GetFileNameWithoutExtension($file))
        foreach ($alias in (ConvertFrom-Json ([System.IO.File]::ReadAllText($file))).aliases) {
            if ($alias -is [string]) { [void]$known.Add($alias) } else { [void]$known.Add($alias.name) }
        }
    }

    New-Item -ItemType Directory -Path $retiredDir -Force | Out-Null
    $retired = @()
    foreach ($file in @(Get-ChildItem $previousDir -Filter '*.svg' -ErrorAction SilentlyContinue)) {
        if ($known.Contains($file.BaseName) -or $Drop -contains $file.BaseName) { continue }
        Copy-Item (Join-Path $previousDir "$($file.BaseName).*") $retiredDir -Force
        $retired += $file.BaseName
    }
    # An icon Lucide brought back, or now lists as a former name, isn't retired any more.
    foreach ($file in @(Get-ChildItem $retiredDir -Filter '*.svg')) {
        if ($known.Contains($file.BaseName) -or $Drop -contains $file.BaseName) {
            Remove-Item (Join-Path $retiredDir "$($file.BaseName).svg"), (Join-Path $retiredDir "$($file.BaseName).json") -ErrorAction SilentlyContinue
        }
    }
    if ($retired) {
        Write-Host "  Lucide removed $($retired.Count) icons. Kept in catalog/retired: $($retired -join ', ')" -ForegroundColor Yellow
        Write-Host '  If any is a logo removed for trademark reasons, run again with -Drop <name>. List the rest in the CHANGELOG.' -ForegroundColor Yellow
    }

    $svgCount = (Get-ChildItem -Path $iconsDir -Filter '*.svg' | Measure-Object).Count
    Write-Host "  Done: $svgCount icons vendored." -ForegroundColor Green
    Write-Host '  Next: refresh the Blazor icons.json with: $env:SHELLICONS_UPDATE_ICONS_JSON=1; dotnet test tests/ShellIcons.Blazor.Tests'

    Set-Content -Path $versionFile -Value "$Version`n" -Encoding utf8 -NoNewline
}
finally {
    if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }
}
