<#
.SYNOPSIS
    Refresh the vendored Phosphor icons at the version pinned in catalog/phosphor/VERSION.txt.

.DESCRIPTION
    Downloads @phosphor-icons/core from npm, checks it against the hash npm publishes, and writes:
      catalog/phosphor/<weight>.txt   one icon per line: id, then its paths, separated by tabs.
                                      A path that starts with ~ is drawn at 20% opacity (duotone).
      catalog/phosphor/icons.txt      id, aliases, categories, tags (tabs between fields, | between values).
    One file per weight instead of 9,000 SVGs keeps checkouts and builds fast, and a changed icon is one
    changed line. The archive is read in memory; nothing in it is run. Fails if an SVG has anything but
    paths, because the generator would draw it wrong.

.EXAMPLE
    ./scripts/sync-phosphor.ps1
    ./scripts/sync-phosphor.ps1 -Version 2.1.1
#>
[CmdletBinding()]
param(
    [string]$Version
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$catalogDir = Join-Path (Split-Path -Parent $PSScriptRoot) 'catalog/phosphor'
$versionFile = Join-Path $catalogDir 'VERSION.txt'
if (-not $Version) { $Version = (Get-Content $versionFile -Raw).Trim() }

$weights = 'thin', 'light', 'regular', 'bold', 'fill', 'duotone'

Write-Host "Syncing Phosphor $Version -> $catalogDir" -ForegroundColor Cyan
$package = Invoke-RestMethod "https://registry.npmjs.org/@phosphor-icons/core/$Version"
$download = Invoke-WebRequest $package.dist.tarball -UseBasicParsing
$archive = [byte[]]$download.RawContentStream.ToArray()

$sha = [System.Security.Cryptography.SHA512]::Create()
$hash = 'sha512-' + [Convert]::ToBase64String($sha.ComputeHash($archive))
if ($hash -ne $package.dist.integrity) { throw "The download doesn't match npm's hash: $hash" }

$gzip = New-Object System.IO.Compression.GZipStream((New-Object System.IO.MemoryStream(, $archive)), [System.IO.Compression.CompressionMode]::Decompress)
$unpacked = New-Object System.IO.MemoryStream
$gzip.CopyTo($unpacked)
$tar = $unpacked.ToArray()

$icons = @{}
foreach ($w in $weights) { $icons[$w] = New-Object 'System.Collections.Generic.SortedDictionary[string,string]' ([StringComparer]::Ordinal) }
$metadata = $null
$ascii = [System.Text.Encoding]::ASCII
$utf8 = New-Object System.Text.UTF8Encoding($false)

# tar: a 512-byte header (name at 0, octal size at 124), then the content padded to 512 bytes.
for ($at = 0; $at + 512 -le $tar.Length -and $tar[$at] -ne 0;) {
    $name = $ascii.GetString($tar, $at, 100).Trim([char]0)
    $size = [Convert]::ToInt32($ascii.GetString($tar, $at + 124, 12).Trim([char]0, ' '), 8)

    if ($name -match '^package/assets/(\w+)/([a-z0-9-]+)\.svg$') {
        $weight = $Matches[1]
        $id = $Matches[2]
        if ($weight -ne 'regular') { $id = $id -replace "-$weight$", '' }

        $svg = $utf8.GetString($tar, $at + 512, $size)
        if ($svg -notmatch '^\s*<svg xmlns="http://www\.w3\.org/2000/svg" viewBox="0 0 256 256" fill="currentColor">(.*)</svg>\s*$') { throw "Unexpected <svg> in $name" }
        $inner = $Matches[1]
        $paths = [regex]::Matches($inner, '<path d="([^"\t]+)"( opacity="0\.2")?/>')
        if ((-join ($paths | ForEach-Object Value)) -ne $inner) { throw "$name has more than plain paths" }

        $icons[$weight][$id] = ($paths | ForEach-Object { if ($_.Groups[2].Success) { "~$($_.Groups[1].Value)" } else { $_.Groups[1].Value } }) -join "`t"
    }
    elseif ($name -eq 'package/dist/index.mjs') { $metadata = $utf8.GetString($tar, $at + 512, $size) }

    $at += 512 + [int]([Math]::Ceiling($size / 512) * 512)
}

$ids = @($icons['regular'].Keys)
if ($ids.Count -eq 0) { throw 'No icons in the archive.' }
foreach ($w in $weights) {
    if (Compare-Object $ids @($icons[$w].Keys)) { throw "The $w weight doesn't have the same icons as regular." }
}

# Categories are written as constants: (e.BRAND = "brands") and then [e.BRAND, e.MEDIA].
$enum = [regex]::Match($metadata, '(\w+) = /\* @__PURE__ \*/ \(\((\w)\) => \(((?:(?!=> \().)*?ARROWS(?:(?!=> \().)*?)\)\)').Groups
$categoryNames = @{}
foreach ($m in [regex]::Matches($enum[3].Value, '\.(\w+) = "([^"]+)"')) { $categoryNames[$m.Groups[1].Value] = $m.Groups[2].Value }

$lines = New-Object System.Collections.Generic.List[string]
$described = @{}
foreach ($m in [regex]::Matches($metadata, '(?s)\n  \{\n    name: "([^"]+)",(.*?)\n  \}')) {
    $body = $m.Groups[2].Value
    $alias = [regex]::Match($body, '(?s)alias: \{\s*name: "([^"]+)"').Groups[1].Value
    $categories = [regex]::Matches([regex]::Match($body, '(?s)\bcategories: \[(.*?)\]').Groups[1].Value, '\w+\.(\w+)') |
        ForEach-Object { $n = $categoryNames[$_.Groups[1].Value]; if (-not $n) { throw "Unknown category $_" }; $n }
    $tags = [regex]::Matches([regex]::Match($body, '(?s)\btags: \[(.*?)\]').Groups[1].Value, '"([^"]*)"') |
        ForEach-Object { $_.Groups[1].Value.Trim() } | Where-Object { $_ -and $_ -notmatch '^\*' } | Select-Object -Unique
    $described[$m.Groups[1].Value] = "$alias`t$($categories -join '|')`t$($tags -join '|')"
}
foreach ($id in $ids) {
    if (-not $described.ContainsKey($id)) { throw "No metadata for $id" }
    $lines.Add("$id`t$($described[$id])")
}

New-Item -ItemType Directory -Path $catalogDir -Force | Out-Null
foreach ($w in $weights) {
    $text = ($icons[$w].GetEnumerator() | ForEach-Object { "$($_.Key)`t$($_.Value)" }) -join "`n"
    [System.IO.File]::WriteAllText((Join-Path $catalogDir "$w.txt"), "$text`n", $utf8)
}
[System.IO.File]::WriteAllText((Join-Path $catalogDir 'icons.txt'), "$($lines -join "`n")`n", $utf8)
[System.IO.File]::WriteAllText($versionFile, "$Version`n", $utf8)

Write-Host "  Done: $($ids.Count) icons in $($weights.Count) weights." -ForegroundColor Green
