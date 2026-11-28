param([switch]$UseCheckedBuild)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $project 'dist'
. (Join-Path $project 'BuildReceipt.ps1')
$canReuse = $false
if ($UseCheckedBuild) {
    try {
        $receipt = Get-Content -LiteralPath (Join-Path $dist 'checked-build.json') -Raw | ConvertFrom-Json
        $hashes = @(Get-TraitRanksBuildHashes -Project $project -GameRoot $receipt.GameRoot)
        $canReuse = ($hashes -join "`n") -ceq ($receipt.Hashes -join "`n")
    }
    catch {
        $canReuse = $false
    }
    if (!$canReuse) { 'Checked build is missing or stale. Rebuilding.' }
}
if (!$canReuse) {
    & (Join-Path $project 'build.ps1') -Check
}

$preview = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'assets/preview.jpg')
if ($preview.Length -ge 1MB) { throw 'Workshop preview must be smaller than 1 MB.' }
foreach ($file in @('gallery/01-upgrade-flow.jpg', 'gallery/02-example-effects.jpg')) {
    if (!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $file) -PathType Leaf)) { throw "Missing $file" }
}

$manifest = [xml](Get-Content -LiteralPath (Join-Path $dist 'manifest.xml') -Raw)
$sourceManifest = [xml](Get-Content -LiteralPath (Join-Path $project 'manifest.xml') -Raw)
$version = $manifest.Manifest.ModVersion
if ($manifest.Manifest.ID -ne 'traitranks' -or $version -ne $sourceManifest.Manifest.ModVersion) {
    throw 'The built manifest does not match the current release.'
}
$release = Join-Path $PSScriptRoot 'release'
$staged = Join-Path $release 'TraitRanks'
New-Item -ItemType Directory -Force -Path $staged | Out-Null
$content = @('manifest.xml', 'TraitRanks.dll')
if (@(Get-ChildItem -LiteralPath $staged -Force | Where-Object { $_.PSIsContainer -or $_.Name -notin $content }).Count) {
    throw 'The workshop content directory contains unexpected files.'
}
foreach ($file in $content) {
    Copy-Item -LiteralPath (Join-Path $dist $file) -Destination $staged -Force
}
$archive = Join-Path $release "TraitRanks-$version.zip"
Compress-Archive -LiteralPath $staged -DestinationPath $archive -Force
Get-FileHash -LiteralPath @((Join-Path $staged 'manifest.xml'), (Join-Path $staged 'TraitRanks.dll'), $archive) |
    ForEach-Object { "$($_.Hash)  $([IO.Path]::GetFileName($_.Path))" } |
    Set-Content -LiteralPath (Join-Path $release "TraitRanks-$version.sha256.txt") -Encoding utf8
"Prepared workshop content $staged"
"Prepared manual-install archive $archive"
