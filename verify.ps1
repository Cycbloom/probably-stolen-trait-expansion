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
    $readInstructions = [HarmonyLib.PatchProcessor].GetMethod('GetOriginalInstructions',
        [type[]]@([Reflection.MethodBase], [Reflection.Emit.ILGenerator]))
    $ranks = $mod.GetType('TraitRanks.Catalog').GetField('All', $static).GetValue($null)
    $rankType = $mod.GetType('TraitRanks.Rank')
    $originals = @{}
    foreach ($perk in [StartingPerkList]::AllPerkDefinitions()) {
        $originals.Add($perk.id, $perk.cost)
    }
    $thirdIds = New-Object System.Collections.Generic.List[string]
    $expectedTotals = @{ alert = 3; bad_lease = -2; colorful_character = 2; vending = 4; working_pipes = 4; prime_real_estate = 0 }
    $addictionIds = @('nicotine_addiction', 'narcotic_addiction', 'alcohol_addiction', 'gambling_addiction')
    $expectedThirdTotals = @{
        nicotine_addiction = -3; narcotic_addiction = -3; alcohol_addiction = -3; gambling_addiction = -3
        saving = 3; bad_lease = -3; prime_real_estate = 0; proficient_scavenger = 3; secret_admirer = 3; hoarder = 0
    }
    foreach ($rank in $ranks) {
        $id = $rankType.GetField('Id', $instance).GetValue($rank)
        $delta = $rankType.GetField('Delta', $instance).GetValue($rank)
        $delta3 = $rankType.GetField('Delta3', $instance).GetValue($rank)
        if (!$originals.ContainsKey($id)) { throw "Unknown or duplicate rank $id" }
        if ($expectedTotals.ContainsKey($id) -and $originals[$id] + $delta -ne $expectedTotals[$id]) {
            throw "Unexpected total cost for $id"
        }
        if ($delta -eq 0) {
            if ($id -notin @('hoarder', 'prime_real_estate')) { throw "Unexpected zero cost delta for $id" }
        } elseif ($originals[$id] -ne 0 -and [Math]::Sign($delta) -ne [Math]::Sign($originals[$id])) {
            throw "Unexpected cost delta for $id"
        }
        if ($null -ne $delta3) {
            if ($delta3 -eq 0 -and $id -notin @('prime_real_estate', 'hoarder')) { throw "Zero level-3 delta for $id" }
            if ($originals[$id] -ne 0 -and [Math]::Sign($delta3) -ne [Math]::Sign($originals[$id])) {
                throw "Unexpected level-3 cost delta for $id"
            }
            $original = [StartingPerk]::new()
            $original.cost = $originals[$id]
            $rankType.GetField('Original', $instance).SetValue($rank, $original)
            if ($rankType.GetProperty('ThirdCost', $instance).GetValue($rank) -ne $expectedThirdTotals[$id]) {
                throw "Unexpected total cost for $id III"
            }
            $thirdIds.Add($id)
        }
        $originals.Remove($id)
    }
    $singleRank = @('maimed', 'banned_commissary', 'illiterate',
        'short_sleeper', 'minimalist', 'ascetic', 'tapehead', 'makeshift_reactor', 'degenerative_osteoarthritis')
    $missing = @($singleRank | Where-Object { !$originals.ContainsKey($_) })
    if ($originals.Count -ne $singleRank.Count -or $missing.Count -ne 0) {
        throw "Unexpected single-rank perks. Found: $($originals.Keys -join ', ')"
    }
    "PASS Native perk coverage ($($ranks.Count) upgrades, $($singleRank.Count) single-rank perks)"

    $expectedThird = @($expectedThirdTotals.Keys)
    $missingThird = @($expectedThird | Where-Object { $thirdIds -notcontains $_ })
    $extraThird = @($thirdIds | Where-Object { $expectedThird -notcontains $_ })
    if ($missingThird.Count -ne 0 -or $extraThird.Count -ne 0) {
        throw "Unexpected level-3 coverage. Found: $($thirdIds -join ', ')"
    }
    "PASS Level-3 coverage ($($thirdIds.Count) perks: $($thirdIds -join ', '))"

    $arthritis = [StartingPerk]::new()
    $arthritis.id = 'degenerative_osteoarthritis'
    $retiredArthritis = [StartingPerk]::new()
    $retiredArthritis.id = 'traitranks.degenerative_osteoarthritis_2'
    $oldPerks = [System.Collections.Generic.List[StartingPerk]]::new()
    $oldPerks.Add($arthritis)
    $oldPerks.Add($retiredArthritis)
    $forDisplay = $mod.GetType('TraitRanks.RankedStatusDisplay').GetMethod('ForDisplay', $static)
    $shown = $forDisplay.Invoke($null, @(,$oldPerks))
    if ($shown.Count -ne 1 -or $shown[0] -ne $arthritis) { throw 'Retired arthritis rank still appears in the status page' }
    "PASS Old osteoarthritis upgrades display as the vanilla trait"

    $testMod = 'traitranks.verify'
    $savedExternal = [StartingPerk]::new()
    $savedExternal.id = "$testMod.external_perk"
    $savedExternal.cost = 2
    $savedExternal.rawName = 'Saved perk title'
    $externalIcon = "${testMod}:registered_icon"
    $externalPerks = [System.Collections.Generic.List[StartingPerk]]::new()
    $externalPerks.Add($savedExternal)
    [ModHelper]::AddStartingPerk($testMod, $savedExternal.id, 5,
        [StartingPerk+StartingPerkType]::NEGATIVE, $null, $null, $externalIcon, $null, 0, $false)
    try {
        $displayed = $forDisplay.Invoke($null, @(,$externalPerks))[0]
        if ($displayed.iconKey -ne $externalIcon -or $savedExternal.iconKey -or
            $displayed.id -ne $savedExternal.id -or $displayed.cost -ne $savedExternal.cost -or
            $displayed.type -ne $savedExternal.type -or $displayed.rawName -ne $savedExternal.rawName) {
            throw 'Restoring a registered icon must preserve the saved perk and its display data'
        }
        $savedExternal.iconKey = "${testMod}:existing_icon"
        if (![object]::ReferenceEquals($savedExternal, $forDisplay.Invoke($null, @(,$externalPerks))[0])) {
            throw 'A perk with an existing icon must retain it'
        }
    } finally {
        [void][ModHelper]::RemoveStartingPerks($testMod)
    }
    $savedExternal.iconKey = $null
    if (![object]::ReferenceEquals($savedExternal, $forDisplay.Invoke($null, @(,$externalPerks))[0])) {
        throw 'A perk with no registered definition must pass through unchanged'
    }
    "PASS Status display restores registered mod icons missing from saved traits"

    $hasThird = $rankType.GetProperty('HasThird', $instance)
    $getNext = $mod.GetType('TraitRanks.PerkBadge').GetMethod('GetNextRank', $static)
    $getStatusBadgeRank = $mod.GetType('TraitRanks.CalendarRankBadges').GetMethod('GetBadgeRank', $static)
    $statusBadgeCatalog = $mod.GetType('TraitRanks.Catalog').GetField('ByBase', $static).GetValue($null)
    $externalPerk = [StartingPerk]::new()
    $externalPerk.id = 'othermod.example_perk'
    if ($null -ne $getStatusBadgeRank.Invoke($null, @($externalPerk)) -or
        $null -ne $getStatusBadgeRank.Invoke($null, @($arthritis))) {
        throw 'The status tab added a rank badge to a trait without a modded upgrade'
    }
    foreach ($rank in $ranks) {
        $original = [StartingPerk]::new()
        $second = [StartingPerk]::new()
        $third = if ($hasThird.GetValue($rank)) { [StartingPerk]::new() } else { $null }
        $rankType.GetField('Upgrade', $instance).SetValue($rank, $second)
        $rankType.GetField('Third', $instance).SetValue($rank, $third)
        if ($null -ne $getNext.Invoke($null, @($rank, $null)) -or
            ![object]::ReferenceEquals($second, $getNext.Invoke($null, @($rank, $original))) -or
            ![object]::ReferenceEquals($third, $getNext.Invoke($null, @($rank, $second))) -or
            $null -ne $getNext.Invoke($null, @($rank, $third))) {
            throw "Unexpected available upgrade for $($rankType.GetField('Id', $instance).GetValue($rank))"
        }
        $id = $rankType.GetField('Id', $instance).GetValue($rank)
        $original.id = $second.id = $id
        if ($null -ne $third) { $third.id = $id }
        $statusBadgeCatalog.Add($id, $rank)
        if (![object]::ReferenceEquals($rank, $getStatusBadgeRank.Invoke($null, @($original))) -or
            ![object]::ReferenceEquals($rank, $getStatusBadgeRank.Invoke($null, @($second))) -or
            ($null -ne $third -and ![object]::ReferenceEquals($rank, $getStatusBadgeRank.Invoke($null, @($third))))) {
            throw "Unexpected status badge eligibility for $id"
        }
        [void]$statusBadgeCatalog.Remove($id)
    }
    "PASS Available grid rank progression ($($ranks.Count) perks)"
    "PASS Status labels identify ranks I, II and III only for perks upgraded by this mod"
    $supplierType = $mod.GetType('TraitRanks.AddictionSuppliers')
    $stockForDay = $supplierType.GetMethod('StockForDay', $static)
    for ($week = 0; $week -lt 7; $week++) {
        $expectedStock = [Math]::Min(6, 2 + $week)
        foreach ($dayInWeek in 2, 4, 6) {
            if ($stockForDay.Invoke($null, @([int]($week * 7 + $dayInWeek))) -ne $expectedStock) {
                throw "Unexpected addiction supplier stock in week $($week + 1)"
            }
        }
    }
    $supplierDays = @($supplierType.GetField('Suppliers', $static).GetValue($null) |
        ForEach-Object { $_.GetType().GetField('VisitDay', $instance).GetValue($_) })
    if ($supplierDays.Count -ne 3 -or (@($supplierDays | Sort-Object -Unique)).Count -ne 3 -or
        @($supplierDays | Where-Object { $_ -lt 1 -or $_ -gt 7 }).Count -ne 0) {
        throw "Addiction supplier visit days must be distinct. Found: $($supplierDays -join ', ')"
    }
    "PASS Addiction supplier stock growth and staggered visits"

    $supplierUnitPrice = $supplierType.GetMethod('SupplierUnitPrice', $static)
    foreach ($penalty in @(0, 8, 10, 18, 30)) {
        $price = $supplierUnitPrice.Invoke($null, @([long]100, $penalty))
        if ($price -ne (100 + $penalty)) { throw "Unexpected supplier price at $penalty% addiction penalty" }
    }
    $cigarettePrice = $supplierUnitPrice.Invoke($null, @([long]100, 10))
    $wholesaler = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([StoreClient])
    $wholesaler.SetWholesale(15)
    if ([RNG]::CalculatePercentageOff([int](2 * $cigarettePrice), $wholesaler.wholesaleDiscount) -ne 187) {
        throw 'Expected the wholesale discount to apply after the addiction penalty'
    }
    "PASS Addiction supplier prices include the active penalty before wholesale discount"

    $mindType = $mod.GetType('TraitRanks.RankedMindReprogrammer')
    $pricePatch = $mindType.GetNestedType('GetCost', [Reflection.BindingFlags]::NonPublic).GetMethod('Postfix', $static)
    $resolveMindCost = $mindType.GetMethod('ResolveCost', $static)
    $mindApply = [MindReprogrammerHelper].GetMethod('Apply')
    $nativeApply = $readInstructions.Invoke($null, @($mindApply, $null))
    $costReads = $mindType.GetNestedType('CostReads', [Reflection.BindingFlags]::NonPublic).GetMethod('Transpiler', $static)
    $patchedApply = $costReads.Invoke($null, @($nativeApply, $mindApply))
    $chargeField = $null
    for ($i = 0; $i -lt $patchedApply.Count - 1; $i++) {
        if ($patchedApply[$i].operand -eq $resolveMindCost -and $patchedApply[$i + 1].opcode -eq [Reflection.Emit.OpCodes]::Stfld) {
            $chargeField = $patchedApply[$i + 1].operand
            break
        }
    }
    if ($null -eq $chargeField -or $chargeField.Name -ne 'cost') { throw 'Rank price is not passed to the native charge field' }
    $machineField = $chargeField.DeclaringType.GetField('item', $instance)
    $nativeChargeActions = @($patchedApply | Where-Object {
        $_.opcode -eq [Reflection.Emit.OpCodes]::Ldftn -and $_.operand.DeclaringType -eq $chargeField.DeclaringType
    } | ForEach-Object operand)
    if ($nativeChargeActions.Count -ne 2) { throw 'Could not locate native deduction and cooldown actions' }
    $startRemoval = $mindType.GetMethod('Prefix', $static)
    $finishRemoval = $mindType.GetMethod('Finalizer', $static)
    $allowRemoval = $mod.GetType('TraitRanks.LockedAddictionRemoval').GetMethod('Prefix', $static)
    $mindUpgrades = $mod.GetType('TraitRanks.MindRankUpgrades')
    $rankForMindUI = $mindUpgrades.GetMethod('CurrentRankDefinition', $static)
    $synaprest = $mod.GetType('TraitRanks.SynaprestEligibility')
    $canUseSynaprest = $synaprest.GetMethod('Postfix', $static)
    $filterSynaprest = $synaprest.GetMethod('FilterCurable', $static)
    $lotteryVisits = $mod.GetType('TraitRanks.ExtraLotteryRep').GetMethod('IsExtraVisitDay', $static)
    $registry = $mod.GetType('TraitRanks.Catalog').GetField('ByBase', $static).GetValue($null)
    $storeField = [PlayerStore].GetField('instance', $static)
    $previousStore = $storeField.GetValue($null)
    $store = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([PlayerStore])
    $store.startingPerks = [System.Collections.Generic.List[StartingPerk]]::new()
    $store.healthData = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([HealthData])

    $active = $mod.GetType('TraitRanks.Core').GetMethod('Active', $static)
    $supplierQuote = $supplierType.GetNestedType('SupplierPrice', [Reflection.BindingFlags]::NonPublic).GetMethod('Postfix', $static)
    $storeField.SetValue($null, $null)
    try {
        $rank = $ranks | Where-Object { $rankType.GetField('Id', $instance).GetValue($_) -eq 'saving' } | Select-Object -First 1
        $registry.Add('saving', $rank)
        $quote = [object[]]@($null, [long]100)
        $supplierQuote.Invoke($null, $quote)
        if ([PlayerStore]::HasInstance -or $active.Invoke($null, @('saving')) -or $quote[1] -ne 100) {
            throw 'A menu-time pricing or rank check unexpectedly created a player store'
        }
    }
    finally {
        $registry.Clear()
        $storeField.SetValue($null, $previousStore)
    }
    "PASS Menu-time rank and pricing checks leave the player store uninitialized"

    $storeField.SetValue($null, $store)
    try {
        $args = [object[]]@([HealthData]::CanUseSynaprest())
        $canUseSynaprest.Invoke($null, $args)
        if ($args[0]) { throw 'Synaprest was available with no addictions' }
        foreach ($rank in $ranks) {
            $id = $rankType.GetField('Id', $instance).GetValue($rank)
            if ($id -notin $addictionIds) { continue }
            $registry.Add($id, $rank)
            $original = $rankType.GetField('Original', $instance).GetValue($rank)
            $original.id = $id
            $marker = [StartingPerk]::new()
            $marker.id = "traitranks.$($id)_2"
            $store.startingPerks.Add($original)
            $store.startingPerks.Add($marker)
            if ($id -eq 'gambling_addiction') {
                foreach ($level in @(1, 2, 3)) {
                    $marker.id = "traitranks.gambling_addiction_$level"
                    $extraDays = @(for ($day = 7; $day -le 13; $day++) {
                        if ($lotteryVisits.Invoke($null, @($day))) { $day }
                    })
                    $expected = if ($level -eq 3) { @(8, 13) } elseif ($level -eq 2) { @(8) } else { @() }
                    if (($extraDays -join ',') -ne ($expected -join ',')) { throw "Unexpected lottery visits at rank $level" }
                }
                $marker.id = 'traitranks.gambling_addiction_2'
            }
            $args = [object[]]@([HealthData]::CanUseSynaprest())
            $canUseSynaprest.Invoke($null, $args)
            if (!$args[0]) { throw "Synaprest could not cure $id II" }
            $args = [object[]]@($original, [int]1)
            $pricePatch.Invoke($null, $args)
            if ($args[1] -ne 2) { throw "Expected two charges for $id II" }

            $marker.id = "traitranks.$($id)_3"
            $third = $rankType.GetField('Third', $instance).GetValue($rank)
            if (![object]::ReferenceEquals($third, $rankForMindUI.Invoke($null, @($rank, $original)))) {
                throw "Mind Reprogrammer UI does not show the level-3 definition for $id"
            }
            $args = [object[]]@($original, [int]1)
            $pricePatch.Invoke($null, $args)
            if ($args[1] -ne 3 -or $allowRemoval.Invoke($null, @($id))) {
                throw "Expected three charges and ordinary removal blocked for $id III"
            }
            $args = [object[]]@([HealthData]::CanUseSynaprest())
            $canUseSynaprest.Invoke($null, $args)
            if ($args[0]) { throw "Synaprest was available with only $id III" }

            $curable = [StartingPerk]::new()
            $curable.id = if ($id -eq 'gambling_addiction') { 'nicotine_addiction' } else { 'gambling_addiction' }
            $store.startingPerks.Add($curable)
            $args = [object[]]@([HealthData]::CanUseSynaprest())
            $canUseSynaprest.Invoke($null, $args)
            $candidates = $filterSynaprest.Invoke($null, @(,$store.healthData.GetAddictions()))
            if (!$args[0] -or $candidates.Count -ne 1 -or $candidates[0] -ne $curable.id) {
                throw "Synaprest did not restrict mixed addictions to curable candidates with $id III"
            }
            [void]$store.startingPerks.Remove($curable)

            $machine = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([GameItemElement])
            $machine.modifiedState = [TagSystem]::new()
            $chargeTag = $machine.modifiedState.GetTag([MindReprogrammerHelper]::CHARGE_INT)
            [void]$chargeTag.Enable().SetInt(2)
            $state = [object[]]@($machine, $original, $null)
            if ($startRemoval.Invoke($null, $state)) { throw "$id III could be removed with only two charges" }
            $finishRemoval.Invoke($null, @($state[2]))

            [void]$chargeTag.SetInt(4)
            $state = [object[]]@($machine, $original, $null)
            if (!$startRemoval.Invoke($null, $state)) { throw "$id III could not be removed with four charges" }
            try {
                if (!$allowRemoval.Invoke($null, @($id))) {
                    throw "Mind Reprogrammer could not remove $id III"
                }
                [StartingPerk]::RemovePerk($id)
                [void]$store.startingPerks.Remove($marker)
                # The native getter can still yield 1 after removal. Test the value written to the real debit callbacks.
                $paidCost = $resolveMindCost.Invoke($null, @([int]1, $original))
                $cooldownTag = $machine.modifiedState.GetTag([MindReprogrammerHelper]::COOLDOWN_DAYS_INT)
                $closure = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($chargeField.DeclaringType)
                $machineField.SetValue($closure, $machine)
                $chargeField.SetValue($closure, $paidCost)
                $nativeChargeActions[0].Invoke($closure, @($chargeTag))
                $nativeChargeActions[1].Invoke($closure, @($cooldownTag))
                if ($chargeTag.GetInt() -ne 1 -or $cooldownTag.GetInt() -ne 15 -or $store.startingPerks.Count -ne 0) {
                    throw "Native removal for $id III did not spend 3 of 4 charges and set a 15-day cooldown"
                }
            }
            finally {
                $finishRemoval.Invoke($null, @($state[2]))
            }
        }
    }
    finally {
        $registry.Clear()
        $storeField.SetValue($null, $previousStore)
    }
    "PASS Native Mind Reprogrammer debits three charges and sets a 15-day cooldown for each addiction III"
    "PASS Synaprest eligibility and curable candidate filtering"
    "PASS Lottery representative adds Monday at II and Saturday at III"

    $nextMindUpgrade = $mindUpgrades.GetMethod('TryGetUpgrade', $static)
    $setMindUpgrade = $mindUpgrades.GetMethod('SetUpgradeMarker', $static)
    $editable = [MindReprogrammerHelper]::GetEditablePerks()
    $storeField.SetValue($null, $store)
    try {
        foreach ($id in @('intimidating', 'proficient_scavenger', 'alert')) {
            $store.startingPerks.Clear()
            $original = ($editable | Where-Object id -EQ $id | Select-Object -First 1).PSObject.BaseObject
            $rank = ($ranks | Where-Object { $rankType.GetField('Id', $instance).GetValue($_) -eq $id } | Select-Object -First 1).PSObject.BaseObject
            $registry.Add($id, $rank)
            $rankType.GetField('Original', $instance).SetValue($rank, $original)
            $secondMarker = [StartingPerk]::new()
            $secondMarker.id = "traitranks.$($id)_2"
            $rankType.GetField('Marker', $instance).SetValue($rank, $secondMarker)
            $thirdMarker = [StartingPerk]::new()
            $thirdMarker.id = "traitranks.$($id)_3"
            if ($id -eq 'proficient_scavenger') { $rankType.GetField('Marker3', $instance).SetValue($rank, $thirdMarker) }

            $args = [object[]]@($original, $null, [int]0)
            if ($nextMindUpgrade.Invoke($null, $args)) { throw "Unowned trait $id could skip level I" }
            $store.startingPerks.Add($original)
            $args = [object[]]@($original, $null, [int]0)
            $canUpgrade = $nextMindUpgrade.Invoke($null, $args)
            if ($id -eq 'alert') {
                if ($canUpgrade) { throw 'Mind Reprogrammer allowed an opening equipment upgrade' }
                continue
            }
            $cost = if ($id -eq 'intimidating') { 2 } else { 1 }
            if (!$canUpgrade -or $args[2] -ne $cost -or $args[1] -ne $secondMarker) { throw "Wrong I to II upgrade for $id" }
            $setMindUpgrade.Invoke($null, @($store.startingPerks, $rank, $secondMarker))
            if ($store.startingPerks.Count -ne 2 -or !$store.startingPerks.Contains($original)) {
                throw "Rank upgrade did not retain original $id"
            }
            $args = [object[]]@($original, [int]0)
            $pricePatch.Invoke($null, $args)
            if ($args[1] -ne ($original.cost + $cost)) { throw "Wrong removal price after upgrading $id" }

            $args = [object[]]@($original, $null, [int]0)
            if ($id -eq 'proficient_scavenger') {
                if (!$nextMindUpgrade.Invoke($null, $args) -or $args[2] -ne 1 -or $args[1] -ne $thirdMarker) {
                    throw 'Scavenger could not upgrade from II to III at the incremental cost'
                }
                $setMindUpgrade.Invoke($null, @($store.startingPerks, $rank, $thirdMarker))
                if ($store.startingPerks.Count -ne 2 -or $store.startingPerks.Contains($secondMarker) -or
                    !$store.startingPerks.Contains($thirdMarker)) { throw 'Scavenger upgrade did not replace the previous rank marker' }
                $args = [object[]]@($original, $null, [int]0)
            }
            if ($nextMindUpgrade.Invoke($null, $args)) { throw "Mind Reprogrammer could upgrade $id past its maximum" }
        }
    }
    finally {
        $registry.Clear()
        $storeField.SetValue($null, $previousStore)
    }
    "PASS Mind Reprogrammer requires the previous rank and charges the upgrade difference"

    $guardActivation = $synaprest.GetNestedType('GuardActivation', [Reflection.BindingFlags]::NonPublic).GetMethod('Postfix', $static)
    $injector = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([GameItemElement])
    $activation = @{ Allowed = $false; Count = 0 }
    $injector.mayActivateSlotItemFunc = [Func[GameItem, GameInventory, SlotMarker, bool]]{ $activation.Allowed }
    $injector.onActivateSlotItemFunc = [Action[GameItem, GameInventory, SlotMarker]]{ $activation.Count++ }
    $guardActivation.Invoke($null, @($injector))
    $injector.onActivateSlotItemFunc.Invoke($injector, $null, $null)
    if ($activation.Count -ne 0) { throw 'Ineligible Synaprest still ran the native consume action' }
    $activation.Allowed = $true
    $injector.onActivateSlotItemFunc.Invoke($injector, $null, $null)
    if ($activation.Count -ne 1) { throw 'Eligible Synaprest did not run the native consume action' }
    "PASS Synaprest activation checks eligibility before consuming"

    $admirerChance = $mod.GetType('TraitRanks.AdmirerGiftChance').GetMethod('Postfix', $static)
    $scavengerBonus = $mod.GetType('TraitRanks.NativeTuning').GetMethod('ChooseInt', $static)
    $customerCount = $mod.GetType('TraitRanks.CustomerTraffic').GetMethod('ApplyRankAdjustments', $static)
    $showcaseSlots = $mod.GetType('TraitRanks.PrimeRealEstateShowcase').GetMethod('Postfix', $static)
    $startingBonuses = $mod.GetType('TraitRanks.StartingBonuses').GetMethod('Postfix', $static)
    $store.storeClientManager = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([StoreClientManager])
    $storeField.SetValue($null, $store)
    try {
        $store.startingPerks.Clear()
        foreach ($rank in $ranks) {
            $id = $rankType.GetField('Id', $instance).GetValue($rank)
            if ($id -notin @('proficient_scavenger', 'secret_admirer', 'prime_real_estate', 'bad_lease')) { continue }
            $registry.Add($id, $rank)
            $base = [StartingPerk]::new()
            $base.id = $id
            $store.startingPerks.Add($base)
        }
        $scavengerMarker = [StartingPerk]::new()
        $admirerMarker = [StartingPerk]::new()
        $primeMarker = [StartingPerk]::new()
        $leaseMarker = [StartingPerk]::new()
        $store.startingPerks.Add($scavengerMarker)
        $store.startingPerks.Add($admirerMarker)
        $store.startingPerks.Add($primeMarker)
        for ($level = 1; $level -le 3; $level++) {
            $scavengerMarker.id = "traitranks.proficient_scavenger_$level"
            $admirerMarker.id = "traitranks.secret_admirer_$level"
            $primeMarker.id = "traitranks.prime_real_estate_$level"
            # A baseline of two plus the vanilla Prime Real Estate bonus gives three.
            if ($customerCount.Invoke($null, @(3)) -ne @(3, 3, 4)[$level - 1] -or
                $customerCount.Invoke($null, @(5)) -ne @(5, 5, 6)[$level - 1]) {
                throw "Unexpected regular customer count at Prime Real Estate level $level"
            }
            foreach ($nativeSlots in @(1, 4)) {
                $args = [object[]]@($nativeSlots)
                $showcaseSlots.Invoke($null, $args)
                if ($args[0] -ne ($nativeSlots + [int]($level -ge 2))) {
                    throw "Unexpected showcase category limit at Prime Real Estate level $level"
                }
            }
            $store.rentValue = 75
            $startingBonuses.Invoke($null, @())
            if ($store.rentValue -ne @(75, 175, 300)[$level - 1]) {
                throw "Unexpected initial rent surcharge at Prime Real Estate level $level"
            }
            [void]$store.startingPerks.Remove($primeMarker)
            $leaseMarker.id = "traitranks.bad_lease_$level"
            $store.startingPerks.Add($leaseMarker)
            $store.rentValue = 40
            $startingBonuses.Invoke($null, @())
            if ($store.rentValue -ne @(40, 80, 120)[$level - 1]) {
                throw "Unexpected initial rent surcharge at Bad Lease level $level"
            }
            [void]$store.startingPerks.Remove($leaseMarker)
            $store.startingPerks.Add($primeMarker)
            if ($scavengerBonus.Invoke($null, @(2, 'proficient_scavenger', 3)) -ne ($level + 1)) {
                throw "Unexpected extra searches at level $level"
            }
            foreach ($misses in @(0, 3, 4, 5, 0)) {
                $store.storeClientManager.secretAdmirerDaysWithoutGift = $misses
                $baseChance = [StartingPerkContent]::GetSecretAdmirerChance()
                $expected = if ($level -eq 3 -and $misses -ge 4) { 100 }
                    elseif ($level -ge 2) { [RNG]::MultiplyAndRound($baseChance, 1.5, $false) }
                    else { $baseChance }
                $args = [object[]]@($baseChance)
                $admirerChance.Invoke($null, $args)
                if ($args[0] -ne $expected) {
                    throw "Unexpected gift chance at level $level after $misses missed openings"
                }
            }
        }
    }
    finally {
        $registry.Clear()
        $storeField.SetValue($null, $previousStore)
    }
    "PASS Scavenger searches and Secret Admirer guarantee by rank"
    "PASS Prime Real Estate regular traffic, showcase category slots and starting rent by rank"
    "PASS Bad Lease starting rent by rank"

    $hoarderDebris = $mod.GetType('TraitRanks.HoarderDebris')
    $progressLimit = $hoarderDebris.GetMethod('ProgressLimit', $static)
    $toolRewards = $hoarderDebris.GetMethod('ToolRewards', $static)
    $rankTag = $hoarderDebris.GetField('RankTag', $static).GetRawConstantValue()
    $compat = $mod.GetType('TraitRanks.GarbageServiceCompatibility')
    $guardToolClear = $compat.GetMethod('GuardToolClear', $static)
    $guardReward = $compat.GetMethod('GuardClearReward', $static)
    $nativeRewards = [DebrisHelper].GetField('TOOL_REWARDS', $static).GetValue($null)
    foreach ($level in @(0, 2, 3)) {
        $save = [SaveItemNode]::new()
        $save.itemState = [TagSystem]::new()
        if ($level -ne 0) { [void]$save.itemState.GetTag($rankTag).Enable().SetInt($level) }
        $save.OnBeforeSerialize()
        $save.itemState = $null
        $save.OnAfterDeserialize()
        $pile = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([GameItemElement])
        $pile.modifiedState = $save.itemState
        $limit = if ($level -eq 3) { 20 } elseif ($level -eq 2) { 15 } else { 10 }
        if ($progressLimit.Invoke($null, @(10, $pile)) -ne $limit) { throw "Unexpected debris limit for marker $level" }
        if ($level -eq 0 -and $progressLimit.Invoke($null, @(12, $pile)) -ne 12) {
            throw 'Unmarked debris discarded the original progress limit'
        }
        $rewards = $toolRewards.Invoke($null, @($nativeRewards, $pile))
        if ($rewards.Count -ne (3 + [Math]::Max(0, $level - 1)) -or
            $rewards.ContainsKey('screwdriver') -ne ($level -ge 2) -or
            $rewards.ContainsKey('flashlight') -ne ($level -eq 3) -or $nativeRewards.Count -ne 3) {
            throw "Unexpected debris tools or changed native rules for marker $level"
        }
        $args = [object[]]@($pile, $false)
        $shouldRunPartner = $level -eq 0
        if ($guardToolClear.Invoke($null, $args) -ne $shouldRunPartner -or $args[1] -eq $shouldRunPartner -or
            $guardReward.Invoke($null, @(,([object[]]@($pile)))) -ne $shouldRunPartner) {
            throw "Unexpected Garbage Service routing for debris marker $level"
        }
    }
    "PASS Saved debris rank scopes progress, tools and Garbage Service routing to starting piles"
    $extraDebrisTools = $mod.GetType('TraitRanks.ExtraDebrisTools')
    $toolFactories = @($extraDebrisTools.GetMethod('TargetMethods', $static).Invoke($null, @()))
    if ($toolFactories.Count -ne 2 -or @($toolFactories | Where-Object { $_.ReturnType -eq [GameItem] }).Count -ne 2) {
        throw 'Could not find the screwdriver and flashlight factories'
    }
    $tool = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([GameItemElement])
    $extraDebrisTools.GetMethod('Postfix', $static).Invoke($null, @($tool))
    if (!$tool.mayThisTargetItemFunc -or !$tool.canThisTargetItemFunc -or !$tool.onThisTargetItemFunc) {
        throw 'Added debris tools could not attach the native tool-use callbacks'
    }
    "PASS Screwdriver and flashlight attach native debris tool actions"

    $sentinelWarning = $mod.GetType('TraitRanks.SentinelNightWarning').GetMethod('Prefix', $static)
    $health = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([HealthData])
    $health.sentinelPool = 19
    for ($day = 0; $day -le 7; $day++) {
        $health.daysSinceSentinelInjection = $day
        if ($sentinelWarning.Invoke($null, @($health)) -ne ($day -ge 6)) {
            throw "Unexpected Sentinel night warning on day $day since injection"
        }
    }
    "PASS Sentinel warning begins one night before overdue damage"

    $cases = @{
        'NativeTuning' = $null
        'HoarderDebris' = $null
        'RankedStatusDisplay' = $null
        'CustomerTraffic' = @([StoreClientManager].GetMethod('GetNormalCustomerCount'))
        'MindRankUpgrades' = @([MindReprogrammerHelper].GetMethod('RebuildList', $static))
        'RankedMindReprogrammer+CostReads' = $null
        'HandyToolbox' = @([StartingPerkContent].GetMethod('AddHandyToolbox', $static))
        'SynaprestEligibility+CureRandom' = @([HealthData].GetMethod('RemoveOneRandomAddiction'))
    }
    $showcaseCalls = @{
        GetDisplayCaseType = [ShowcaseHelper].GetMethod('GetDisplayCaseType')
        GetDisplayCaseCustomer = [ShowcaseHelper].GetMethod('GetDisplayCaseCustomer')
        RefreshUI = [ClienteleUIManager].GetMethod('RefreshUI', $instance)
    }
    foreach ($route in $showcaseCalls.GetEnumerator()) {
        $called = if ($route.Key -eq 'GetDisplayCaseType') { 'GetShowcaseTypeVisitorCount' } else { 'GetDisplayCaseType' }
        $instructions = $readInstructions.Invoke($null, @($route.Value, $null))
        if (@($instructions | Where-Object { $_.operand -is [Reflection.MethodInfo] -and $_.operand.Name -eq $called }).Count -ne 1) {
            throw "Native showcase route $($route.Key) does not use $called"
        }
    }
    "PASS Showcase forecast and customer scheduling share native category selection"

    $mindRebuild = [MindReprogrammerHelper].GetMethod('RebuildList', $static)
    $upgradeRows = $mindUpgrades.GetMethod('Transpiler', $static)
    foreach ($costFirst in @($true, $false)) {
        $instructions = $readInstructions.Invoke($null, @($mindRebuild, $null))
        if ($costFirst) {
            $instructions = $costReads.Invoke($null, @($instructions, $mindRebuild))
            $instructions = $upgradeRows.Invoke($null, @(,$instructions))
        } else {
            $instructions = $upgradeRows.Invoke($null, @(,$instructions))
            $instructions = $costReads.Invoke($null, @($instructions, $mindRebuild))
        }
        foreach ($name in @('AddUpgradeButton', 'ResolveCost')) {
            if (@($instructions | Where-Object { $_.operand -is [Reflection.MethodInfo] -and $_.operand.Name -eq $name }).Count -ne 1) {
                throw "Combined Mind Reprogrammer patches did not keep $name"
            }
        }
    }
    "PASS The Mind Reprogrammer list composes the price and upgrade patches in both orders"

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
            if ($target.Name -eq 'HandleNewGamePerkBeforeItems') {
                if (!($after | Where-Object { $_.operand -is [Reflection.MethodInfo] -and $_.operand.Name -eq 'PlaceStartingPiles' })) {
                    throw "No starting debris wrapper applied for $target"
                }
            } elseif ($after.Count -le $before.Count) { throw "No edit applied for $target" }
        }
        "PASS $($case.Key) native IL anchors ($(@($targets).Count) methods)"
    }
}
finally {
    $loadContext.remove_Resolving($resolver)
}
