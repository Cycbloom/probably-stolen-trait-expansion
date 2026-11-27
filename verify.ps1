param([string]$Managed, [string]$Dist)
$ErrorActionPreference = 'Stop'
$managedFullPath = (Resolve-Path -LiteralPath $Managed).Path
$resolver = [Func[System.Runtime.Loader.AssemblyLoadContext,Reflection.AssemblyName,Reflection.Assembly]] {
    param($context, $name)
    $dependency = Join-Path $managedFullPath ($name.Name + '.dll')
    if (Test-Path -LiteralPath $dependency) {
        return $context.LoadFromAssemblyPath($dependency)
    }
    return $null
}
$loadContext = [System.Runtime.Loader.AssemblyLoadContext]::Default
$loadContext.add_Resolving($resolver)
try {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $managedFullPath 'DseCecil.dll'))
    [void][Reflection.Assembly]::LoadFrom((Join-Path $managedFullPath 'Assembly-CSharp.dll'))
    [void][Reflection.Assembly]::LoadFrom((Join-Path $managedFullPath '0Harmony.dll'))
    $dll = Join-Path $Dist 'TraitRanks.dll'
    $allowed = [string[]]@(Get-ChildItem -LiteralPath $managedFullPath -Filter '*.dll' | ForEach-Object BaseName)
    $scan = [ModScanner]::Scan([string[]]@($dll), $allowed, $Dist, $true)
    if ($scan.Refused -or $scan.Capabilities.Count -ne 0 -or $scan.HardFlags.Count -ne 0) {
        throw "ModScanner rejected the build. $($scan.Error) $($scan.FormatFindings(40))"
    }
    "PASS ModScanner ($($scan.MethodsScanned) methods, zero capability requests)"

    $mod = [Reflection.Assembly]::LoadFrom($dll)
    $static = [Reflection.BindingFlags]'Public, NonPublic, Static'
    $instance = [Reflection.BindingFlags]'Public, NonPublic, Instance'
    $ranks = $mod.GetType('TraitRanks.Catalog').GetField('All', $static).GetValue($null)
    $rankType = $mod.GetType('TraitRanks.Rank')
    $originals = @{}
    foreach ($perk in [StartingPerkList]::AllPerkDefinitions()) {
        $originals.Add($perk.id, $perk.cost)
    }
    $thirdIds = New-Object System.Collections.Generic.List[string]
    foreach ($rank in $ranks) {
        $id = $rankType.GetField('Id', $instance).GetValue($rank)
        $delta = $rankType.GetField('Delta', $instance).GetValue($rank)
        $delta3 = $rankType.GetField('Delta3', $instance).GetValue($rank)
        if (!$originals.ContainsKey($id)) { throw "Unknown or duplicate rank $id" }
        if ($delta -eq 0) {
            if ($id -notin @('hoarder', 'prime_real_estate')) { throw "Unexpected zero cost delta for $id" }
        } elseif ($originals[$id] -ne 0 -and [Math]::Sign($delta) -ne [Math]::Sign($originals[$id])) {
            throw "Unexpected cost delta for $id"
        }
        if ($null -ne $delta3) {
            if ($delta3 -eq 0) { throw "Zero level-3 delta for $id" }
            if ($originals[$id] -ne 0 -and [Math]::Sign($delta3) -ne [Math]::Sign($originals[$id])) {
                throw "Unexpected level-3 cost delta for $id"
            }
            $thirdIds.Add($id)
        }
        $originals.Remove($id)
    }
    $singleRank = @([StartingPerkList]::ALERT, 'working_pipes', 'maimed', 'banned_commissary', 'illiterate')
    $missing = @($singleRank | Where-Object { !$originals.ContainsKey($_) })
    if ($originals.Count -ne $singleRank.Count -or $missing.Count -ne 0) {
        throw "Expected Alert, working_pipes, maimed, banned_commissary and illiterate to be the only perks without a second rank. Found: $($originals.Keys -join ', ')"
    }
    "PASS Native perk coverage ($($ranks.Count) upgrades; five perks remain single-rank)"

    $expectedThird = @('nicotine_addiction', 'narcotic_addiction', 'alcohol_addiction')
    $missingThird = @($expectedThird | Where-Object { $thirdIds -notcontains $_ })
    $extraThird = @($thirdIds | Where-Object { $expectedThird -notcontains $_ })
    if ($missingThird.Count -ne 0 -or $extraThird.Count -ne 0) {
        throw "Unexpected level-3 coverage. Found: $($thirdIds -join ', ')"
    }
    "PASS Level-3 coverage ($($thirdIds.Count) perks: $($thirdIds -join ', '))"

    $cases = @{
        'NativeTuning' = $null
        'RankedStatusDisplay' = $null
        'CustomerTraffic' = @([StoreClientManager].GetMethod('GetNormalCustomerCount'))
    }
    $readInstructions = [HarmonyLib.PatchProcessor].GetMethod('GetOriginalInstructions',
        [type[]]@([Reflection.MethodBase], [Reflection.Emit.ILGenerator]))
    foreach ($case in $cases.GetEnumerator()) {
        $type = $mod.GetType('TraitRanks.' + $case.Key)
        $targets = $case.Value
        if ($null -eq $targets) {
            $targets = $type.GetMethod('TargetMethods', $static).Invoke($null, @())
        }
        $edit = $type.GetMethod('Transpiler', $static)
        foreach ($target in $targets) {
            $before = $readInstructions.Invoke($null, @($target, $null))
            $arguments = [object[]]::new($edit.GetParameters().Length)
            $arguments[0] = $before
            if ($arguments.Length -eq 2) { $arguments[1] = $target }
            $after = @($edit.Invoke($null, $arguments))
            if ($after.Count -le $before.Count) { throw "No edit applied for $target" }
        }
        "PASS $($case.Key) native IL anchors ($(@($targets).Count) methods)"
    }
}
finally {
    $loadContext.remove_Resolving($resolver)
}
