using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace TraitRanks
{
    [HarmonyPatch(typeof(StartingPerkContent), "HandleNewGamePerk")]
    internal static class StartingBonuses
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            PlayerStore store = PlayerStore.Instance;
            if (Core.Active("saving")) store.playerCash += Core.Active3("saving") ? 200 : 100;
            if (Core.Active("bad_lease")) store.rentValue += 40;
            if (Core.Active("prime_real_estate")) store.rentValue += Core.Active3("prime_real_estate") ? 225 : 100;
            if (Core.Active("convict")) StoreReputation.ModReputationRaw("FACTION_SECURITY", -15);
            if (Core.Active("model_citizen")) StoreReputation.ModReputationRaw("FACTION_SECURITY", 5);
            if (Core.Active("sycophant")) StoreReputation.ModReputationRaw("FACTION_UPPER_LEVEL", 5);
            if (Core.Active("revolution_sympathizer")) StoreReputation.ModReputationRaw("FACTION_REVOLUTION", 5);
            if (Core.Active("known_snitch"))
            {
                StoreReputation.ModReputationRaw("FACTION_REVOLUTION", -10);
                StoreReputation.ModReputationRaw("FACTION_BLACK_MARKET", -10);
            }
            int connections = Core.Active("well_connected") ? 5 : 0;
            if (Core.Active("public_enemy")) connections -= 10;
            if (connections != 0)
            {
                foreach (StoreReputation faction in store.storeReputations)
                    faction.ModReputationRaw(connections);
            }

            if (Core.Active("lucky")) store.healthData.luck += 10;
            if (Core.Active("unlucky")) store.healthData.luck -= 10;
            if (Core.Active("sentinel"))
            {
                store.healthData.sentinelPool = 19;
                GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.invElement, PreBuiltItemHelper.CreateRealGenuineInjector());
            }
            if (Core.Active(Catalog.WorkingPipesId))
            {
                Give("uv_filter");
                Give("aquascan");
            }
            if (Core.Active("vending"))
                UpgradeStartingVendingMachine();
            AddictionSuppliers.GiveStartingItems();
        }

        private static void UpgradeStartingVendingMachine()
        {
            GameItem machine = EmporiumEntry.Instance.vendingMachineElement.childItems
                .Find(item => item.identifier == "vending_machine");
            if (machine == null)
                return;

            const int maxRows = 12;
            machine.ModifyTag(VendingMachineHelper.VENDING_CAPACITY, state => state.SetInt(maxRows), false);
            machine.ModifyTag(VendingMachineHelper.VENDING_ATTRACTIVENESS, state => state.SetInt(100), false);
            GameItem battery = machine.FindAllChildItems().Find(item => item.identifier == "energy_credit");
            if (battery != null)
                PowerHelper.SetPowerSourceAt(battery, battery.ReadTagInt(PowerHelper.POWER_SOURCE_ITEM_MAX_ENERGY));

            VendingMachineHelper.UpdatePowerUsage(machine);
            VendingMachineHelper.GetVendingInventory(machine).SetShape(8, maxRows);
            machine.contentWindow.Validate();
            VendingMachineHelper.UpdateSprite(machine, "vending");
        }

        internal static void Give(string id)
        {
            Give(ModHelper.SpawnItem(id));
        }

        internal static void Give(GameItem item)
        {
            if (item != null)
                GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.invElement, item);
        }
    }

    [HarmonyPatch(typeof(StartingPerkContent), "AddHandyToolbox")]
    internal static class HandyToolbox
    {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var body = new List<CodeInstruction>(instructions);
            var modifyTag = AccessTools.Method(typeof(GameItem), "ModifyTag",
                new[] { typeof(string), typeof(Action<TagState>), typeof(bool) });
            var setup = body.FindAllIndex(code => code.Calls(modifyTag));
            if (setup.Count != 1 || body[setup[0] + 1].opcode != OpCodes.Pop || body[body.Count - 1].opcode != OpCodes.Ret)
                throw new InvalidOperationException("Unexpected starting toolbox setup.");

            // The native tag setter returns the exact toolbox it initialized.
            body.Insert(setup[0] + 1, new CodeInstruction(OpCodes.Dup));
            body.Insert(setup[0] + 2, CodeInstruction.Call(typeof(HandyToolbox), "UnlockSlots"));
            body.Insert(body.Count - 1, new CodeInstruction(OpCodes.Ldloc_0).MoveLabelsFrom(body[body.Count - 1]));
            body.Insert(body.Count - 1, CodeInstruction.Call(typeof(HandyToolbox), "AddExtraTools"));
            return body;
        }

        private static void UnlockSlots(GameItem toolbox)
        {
            if (Core.Active("handy"))
                toolbox.ModifyTag(ToolboxHelper.TOOLBOX_UNLOCKED_SLOTS_INT, state => state.SetInt(6), false);
        }

        private static void AddExtraTools(GameItem toolbox)
        {
            if (!Core.Active("handy")) return;
            AddTool(toolbox, "flashlight");
            AddTool(toolbox, "metal_scanner");
        }

        private static void AddTool(GameItem toolbox, string id)
        {
            GameItem tool = ModHelper.SpawnItem(id);
            if (tool != null && (toolbox.parentInventory == null || GraphUtils.TryAcceptAll(toolbox, tool, -1) > 0))
                StartingBonuses.Give(tool);
        }
    }

    [HarmonyPatch(typeof(StartingPerkContent), "HandleReportRewardConvict")]
    internal static class ConvictReward
    {
        [HarmonyPostfix]
        private static void Postfix(int __0, ref int __result)
        {
            if (Core.Active("convict")) __result = RNG.MultiplyAndRound(__0, 0.625);
        }
    }

    [HarmonyPatch(typeof(StartingPerkContent), "HandleReportRewardModelCitizen")]
    internal static class CitizenReward
    {
        [HarmonyPostfix]
        private static void Postfix(int __0, ref int __result)
        {
            if (Core.Active("model_citizen")) __result = RNG.MultiplyAndRound(__0, 1.75);
        }
    }

    [HarmonyPatch(typeof(StoreService), "UpdateCost")]
    internal static class ServicePrices
    {
        [HarmonyPostfix]
        private static void Postfix(StoreService __instance)
        {
            switch (__instance.id)
            {
                case "JANITORIAL_SERVICE":
                    if (Core.Active("sawyer_crew")) __instance.cost = 0;
                    break;
            }
        }
    }

    [HarmonyPatch(typeof(StartingPerkContent), "GetAgoraphobiaReadyDay")]
    internal static class AgoraphobiaReadyDay
    {
        [HarmonyPostfix]
        private static void Postfix(ref int __result)
        {
            if (__result > 0 && Core.Active("agoraphobia")) __result++;
        }
    }

    [HarmonyPatch(typeof(StartingPerkContent), "GetAgoraphobiaRestNightsLeft")]
    internal static class AgoraphobiaRestNights
    {
        [HarmonyPostfix]
        private static void Postfix(ref int __result)
        {
            if (Core.Active("agoraphobia"))
                __result = Mathf.Clamp(StartingPerkContent.GetAgoraphobiaReadyDay() - StoreStation.GetDayCounter(), 0, 3);
        }
    }

    [HarmonyPatch(typeof(StartingPerkContent), "GetSecretAdmirerChance")]
    internal static class AdmirerGiftChance
    {
        [HarmonyPostfix]
        private static void Postfix(ref int __result)
        {
            const string perk = "secret_admirer";
            if (Core.Active3(perk) && PlayerStore.Instance.storeClientManager.secretAdmirerDaysWithoutGift >= 4)
            {
                __result = 100;
                return;
            }
            if (Core.Active(perk))
                __result = Math.Min(100, RNG.MultiplyAndRound(__result, 1.5));
        }
    }

    [HarmonyPatch(typeof(StoreClientListSpec), "GetBlackmailCost")]
    internal static class BlackmailCost
    {
        [HarmonyPostfix]
        private static void Postfix(ref int __result)
        {
            if (Core.Active("blackmail")) __result = RNG.MultiplyAndRound(__result, 1.5);
        }
    }

    [HarmonyPatch(typeof(ItemFeature), "SetPreExposedValueMod")]
    internal static class NegotiatorPrice
    {
        [HarmonyPrefix]
        private static void Prefix(ItemFeature __instance, ref int __0)
        {
            if ((__instance.identifier == "awfulNegotiatorBuyPenalty" ||
                 __instance.identifier == "awfulNegotiatorSellPenalty") && Core.Active("awful_negotiator"))
                __0 = __0 < 0 ? -8 : 8;
        }
    }

    [HarmonyPatch(typeof(HealthData), "AddSentinelDamageLog")]
    internal static class SentinelNightWarning
    {
        [HarmonyPrefix]
        private static bool Prefix(HealthData __instance)
        {
            return __instance.daysSinceSentinelInjection >= HealthData.SENTINEL_WARNING_DAY;
        }
    }

    [HarmonyPatch(typeof(HealthData), "OnSleep")]
    internal static class LockedAddictionDays
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            HealthData health = PlayerStore.Instance.healthData;
            if (Core.Active("nicotine_addiction") && health.daysSinceNicotineConsumption >= 18)
                health.daysSinceNicotineConsumption = 18;
            if (Core.Active("alcohol_addiction") && health.daysSinceAlcoholConsumption >= 18)
                health.daysSinceAlcoholConsumption = 18;
            if (Core.Active("narcotic_addiction") && health.daysSinceNarcoticConsumption >= 18)
                health.daysSinceNarcoticConsumption = 18;
        }
    }

    [HarmonyPatch(typeof(StartingPerk), "RemovePerk")]
    internal static class LockedAddictionRemoval
    {
        [HarmonyPrefix]
        private static bool Prefix(string __0)
        {
            return RankedMindReprogrammer.IsRemoving(__0) || !IsLocked(__0);
        }

        internal static bool IsLocked(string id)
        {
            return (id == "nicotine_addiction" || id == "alcohol_addiction" || id == "narcotic_addiction") && Core.Active3(id);
        }
    }

    [HarmonyPatch(typeof(HealthData), "CanUseSynaprest")]
    internal static class SynaprestEligibility
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result)
        {
            if (__result)
                __result = FilterCurable(PlayerStore.Instance.healthData.GetAddictions()).Count > 0;
        }

        private static List<string> FilterCurable(List<string> addictions)
        {
            addictions.RemoveAll(LockedAddictionRemoval.IsLocked);
            return addictions;
        }

        [HarmonyPatch(typeof(HealthData), "RemoveOneRandomAddiction")]
        private static class CureRandom
        {
            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var body = new List<CodeInstruction>(instructions);
                var getAddictions = AccessTools.Method(typeof(HealthData), "GetAddictions");
                var calls = body.FindAllIndex(code => code.Calls(getAddictions));
                if (calls.Count != 1)
                    throw new InvalidOperationException("Unexpected Synaprest cure candidates.");
                body.Insert(calls[0] + 1, CodeInstruction.Call(typeof(SynaprestEligibility), "FilterCurable"));
                return body;
            }
        }

        [HarmonyPatch(typeof(ConsumableHelper), "InitSynaprest")]
        private static class GuardActivation
        {
            [HarmonyPostfix]
            private static void Postfix(GameItem __0)
            {
                var activate = __0.onActivateSlotItemFunc;
                var mayActivate = __0.mayActivateSlotItemFunc;
                __0.onActivateSlotItemFunc = (item, inventory, slot) =>
                {
                    if (mayActivate(item, inventory, slot))
                        activate(item, inventory, slot);
                };
            }
        }
    }

    [HarmonyPatch(typeof(HealthData), "GetTotalAddictionPenalty")]
    internal static class AddictionPenaltyBoost
    {
        [HarmonyPostfix]
        private static void Postfix(HealthData __instance, ref int __result)
        {
            if (Core.Active("nicotine_addiction") && __instance.HasNicotineDebuff()) __result += 2;
            if (Core.Active("alcohol_addiction") && __instance.HasAlcoholDebuff()) __result += 2;
            if (Core.Active("narcotic_addiction") && __instance.HasNarcoticDebuff()) __result += 2;
        }
    }

    [HarmonyPatch(typeof(StoreRequest), "StartDay")]
    internal static class ExtraRevRequest
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            if (!Core.Active("revolution_sympathizer"))
                return;
            if (!StoreReputation.IsPerkUnlocked("REV_REQUEST"))
                return;
            if (StoreStation.GetDayCounter() <= 8)
                return;
            if (StoreStation.GetDayCounter() % 7 != 4)
                return;
            StoreRequest.ActivateRequest(StoreRequest.GetRandomRevRequest(), false);
        }
    }

    [HarmonyPatch(typeof(StoreClientManager), "HandleAlwayClient")]
    internal static class ExtraLotteryRep
    {
        [HarmonyPostfix]
        private static void Postfix(StoreClientManager __instance)
        {
            if (!Core.Active("gambling_addiction"))
                return;
            if (!LotteryHelper.IsLotteryUnlocked())
                return;
            if (StoreStation.GetDayCounter() % 7 != 1)
                return;
            __instance.AddClient(StoreClientList.CreateLotteryRep());
        }
    }

    [HarmonyPatch]
    internal static class HoarderTools
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return ModReflect.Target(typeof(DebrisHelper), "CanClearWithTool");
            yield return ModReflect.Target(typeof(DebrisHelper), "ClearWithTool");
            yield return ModReflect.Target(typeof(DebrisHelper), "CreateTooltip");
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var body = new List<CodeInstruction>(instructions);
            var field = AccessTools.Field(typeof(DebrisHelper), "TOOL_REWARDS");
            var reads = body.FindAllIndex(code => code.opcode == OpCodes.Ldsfld && Equals(code.operand, field));
            int expected = __originalMethod.Name == "ClearWithTool" ? 2 : 1;
            if (reads.Count != expected)
                throw new InvalidOperationException("Unexpected debris tool requirements in " + __originalMethod.Name);
            for (int i = reads.Count - 1; i >= 0; i--)
                body.Insert(reads[i] + 1, CodeInstruction.Call(typeof(HoarderTools), "ForCurrentRank"));
            return body;
        }

        private static Dictionary<string, string> ForCurrentRank(Dictionary<string, string> vanilla)
        {
            if (!Core.Active("hoarder"))
                return vanilla;

            var rewards = new Dictionary<string, string>(vanilla, vanilla.Comparer);
            if (!rewards.ContainsKey("screwdriver"))
                rewards.Add("screwdriver", "scrap_metal");
            if (!rewards.ContainsKey("flashlight"))
                rewards.Add("flashlight", "common_electronic");
            return rewards;
        }
    }
}
