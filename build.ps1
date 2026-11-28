param(
    [switch]$Check,
    [switch]$Install,
    [string]$GameRoot = (Join-Path $PSScriptRoot '../..')
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'BuildReceipt.ps1')
$game = (Resolve-Path -LiteralPath $GameRoot).Path
$managed = Join-Path $game 'Probably Stolen_Data/Managed'
$framework = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.7.2'
$compiler = Join-Path $env:windir 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$dll = Join-Path $dist 'TraitRanks.dll'
$distManifest = Join-Path $dist 'manifest.xml'
$receipt = Join-Path $dist 'checked-build.json'
if (Test-Path -LiteralPath $receipt) { Remove-Item -LiteralPath $receipt }
$arguments = @('/noconfig', '/nologo', '/t:library', '/platform:x64', '/optimize+', '/codepage:65001',
    '/nostdlib+', "/out:$dll", "/r:$framework/mscorlib.dll", "/r:$framework/System.dll",
    "/r:$framework/System.Core.dll", "/r:$framework/Facades/netstandard.dll")
$arguments += @($TraitRanksReferences | ForEach-Object { "/r:$managed/$_.dll" })
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | ForEach-Object FullName)
& $compiler @arguments @sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'manifest.xml') -Destination $distManifest -Force
$distLocalization = Join-Path $dist 'Localization'
New-Item -ItemType Directory -Force -Path $distLocalization | Out-Null
$localization = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Localization') -Filter '*.csv' -File |
    Sort-Object Name)
if ($localization.Count -eq 0) { throw 'No localization CSV files found.' }

# Every locale must expose the same keys in the same order, with identical placeholders.
function Read-LocalizationRows([string]$path) {
    $bytes = [System.IO.File]::ReadAllBytes($path)
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        throw "Localization must be UTF-8 without BOM: $path"
    }
    $text = [System.Text.UTF8Encoding]::new($false, $true).GetString($bytes)
    $rows = New-Object System.Collections.Generic.List[object]
    foreach ($line in ($text -split "\r?\n")) {
        if ([string]::IsNullOrWhiteSpace($line)) { continue }
        $match = [regex]::Match($line, '^([A-Za-z0-9_]+),"(.*)"$')
        if (-not $match.Success) { throw "Malformed localization row in ${path}: $line" }
        if ($match.Groups[2].Value.Length -eq 0) { throw "Empty localization value in ${path}: $line" }
        $rows.Add([pscustomobject]@{
            Key = $match.Groups[1].Value
            Value = $match.Groups[2].Value.Replace('""', '"')
        })
    }
    return $rows
}
$baseline = Read-LocalizationRows (Join-Path (Join-Path $PSScriptRoot 'Localization') 'en.csv')
foreach ($file in $localization) {
    $rows = Read-LocalizationRows $file.FullName
    if ($rows.Count -ne $baseline.Count) {
        throw "Localization key count differs: $($file.Name) has $($rows.Count), en.csv has $($baseline.Count)"
    }
    for ($i = 0; $i -lt $baseline.Count; $i++) {
        if ($rows[$i].Key -ne $baseline[$i].Key) {
            throw "Localization key order differs at line $($i + 1): $($file.Name) has $($rows[$i].Key), en.csv has $($baseline[$i].Key)"
        }
        $expected = ([regex]::Matches($baseline[$i].Value, '\{\d+\}') | ForEach-Object Value) -join ','
        $actual = ([regex]::Matches($rows[$i].Value, '\{\d+\}') | ForEach-Object Value) -join ','
        if ($expected -ne $actual) {
            throw "Localization placeholder mismatch ($($file.Name): $($rows[$i].Key)): expected [$expected], found [$actual]"
        }
    }
}
"PASS: Localization ($($localization.Count) locales, $($baseline.Count) keys)"
foreach ($file in $localization) {
    Copy-Item -LiteralPath $file.FullName -Destination $distLocalization -Force
}

if ($Check -or $Install) {
    & (Join-Path $PSScriptRoot 'verify.ps1') -Managed $managed -Dist $dist
    @{ GameRoot = $game; Hashes = @(Get-TraitRanksBuildHashes -Project $PSScriptRoot -GameRoot $game) } |
        ConvertTo-Json | Set-Content -LiteralPath $receipt -Encoding utf8
}
if ($Install) {
    if (Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue) {
        throw 'Exit Probably Stolen before installing.'
    }
    $destination = Join-Path $game 'Mods/TraitRanks'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Copy-Item -LiteralPath @($dll, $distManifest) -Destination $destination -Force
    $destinationLocalization = Join-Path $destination 'Localization'
    New-Item -ItemType Directory -Force -Path $destinationLocalization | Out-Null
    Get-ChildItem -LiteralPath $destinationLocalization -Filter '*.csv' -File |
        Where-Object { $_.BaseName -notin @($localization | ForEach-Object BaseName) } |
        Remove-Item -Force
    foreach ($file in $localization) {
        Copy-Item -LiteralPath (Join-Path $distLocalization $file.Name) -Destination $destinationLocalization -Force
    }
    $installedFiles = @($dll, $distManifest) +
        @($localization | ForEach-Object { Join-Path $distLocalization $_.Name })
    foreach ($file in $installedFiles) {
        $installed = if ((Split-Path -Parent $file) -eq $distLocalization) {
            Join-Path $destinationLocalization ([IO.Path]::GetFileName($file))
        } else {
            Join-Path $destination ([IO.Path]::GetFileName($file))
        }
        if ((Get-FileHash -LiteralPath $file).Hash -ne (Get-FileHash -LiteralPath $installed).Hash) {
            throw "Installed file differs from the checked build: $installed"
        }
    }
    "Installed $destination"
}
"Built $dll"
