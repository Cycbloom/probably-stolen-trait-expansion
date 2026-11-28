$TraitRanksReferences = @('Assembly-CSharp', '0Harmony', 'UnityEngine.CoreModule', 'UnityEngine.UI',
    'UnityEngine.UIModule', 'UnityEngine.TextRenderingModule', 'Unity.Localization', 'Unity.TextMeshPro')

function Get-TraitRanksBuildHashes {
    param([string]$Project, [string]$GameRoot)

    $managed = Join-Path $GameRoot 'Probably Stolen_Data/Managed'
    $files = @('build.ps1', 'BuildReceipt.ps1', 'verify.ps1', 'manifest.xml', 'dist/manifest.xml', 'dist/TraitRanks.dll') |
        ForEach-Object { Join-Path $Project $_ }
    $files += @(Get-ChildItem -LiteralPath (Join-Path $Project 'src') -Filter '*.cs' -File |
        Sort-Object Name | ForEach-Object FullName)
    $files += @(Get-ChildItem -LiteralPath (Join-Path $Project 'Localization') -Filter '*.csv' -File -ErrorAction SilentlyContinue |
        Sort-Object Name | ForEach-Object FullName)
    $files += @(Get-ChildItem -LiteralPath (Join-Path $Project 'dist/Localization') -Filter '*.csv' -File -ErrorAction SilentlyContinue |
        Sort-Object Name | ForEach-Object FullName)
    $files += @($TraitRanksReferences + 'DseCecil') |
        ForEach-Object { Join-Path $managed "$_.dll" }

    Get-FileHash -LiteralPath $files | ForEach-Object { "$([IO.Path]::GetFileName($_.Path)) $($_.Hash)" }
}
