param(
    [switch]$Check,
    [switch]$Install,
    [string]$GameRoot = (Join-Path $PSScriptRoot '../..')
)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GameRoot).Path
$managed = Join-Path $game 'Probably Stolen_Data/Managed'
$framework = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.7.2'
$compiler = Join-Path $env:windir 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$dll = Join-Path $dist 'TraitRanks.dll'
$references = @('Assembly-CSharp', '0Harmony', 'UnityEngine.CoreModule', 'UnityEngine.UI',
    'UnityEngine.UIModule', 'UnityEngine.TextRenderingModule', 'Unity.Localization', 'Unity.TextMeshPro')
$arguments = @('/noconfig', '/nologo', '/t:library', '/platform:x64', '/optimize+', '/codepage:65001',
    '/nostdlib+', "/out:$dll", "/r:$framework/mscorlib.dll", "/r:$framework/System.dll",
    "/r:$framework/System.Core.dll", "/r:$framework/Facades/netstandard.dll")
$arguments += @($references | ForEach-Object { "/r:$managed/$_.dll" })
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | ForEach-Object FullName)
& $compiler @arguments @sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'manifest.xml') -Destination $dist -Force

if ($Check) {
    & (Join-Path $PSScriptRoot 'verify.ps1') -Managed $managed -Dist $dist
}
if ($Install) {
    if (Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue) {
        throw 'Exit Probably Stolen before installing.'
    }
    $destination = Join-Path $game 'Mods/TraitRanks'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Get-ChildItem -LiteralPath $dist | Copy-Item -Destination $destination -Force
    "Installed $destination"
}
"Built $dll"
