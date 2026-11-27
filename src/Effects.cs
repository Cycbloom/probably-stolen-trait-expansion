using System;
using System.Collections.Generic;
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
            if (Core.Active("saving")) store.playerCash += 150;
            if (Core.Active("bad_lease")) store.rentValue += 40;
            if (Core.Active("prime_real_estate")) store.rentValue += 125;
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
            if (Core.Active("sentinel")) store.healthData.sentinelPool = 19;
            if (Core.Active("handy"))
            {
                Give("screwdriver");
                Give("crowbar");
            }
            if (Core.Active("tapehead"))
            {
                Give("cassette8d");
                Give("cassette9d");
            }
            HoarderTools.Sync();
        }

        private static void Give(string id)
        {
            GameItem item = ModHelper.SpawnItem(id);
            if (item != null)
                GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.invElement, item);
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
            if (Core.Active("model_citizen")) __result = RNG.MultiplyAndRound(__0, 2.0);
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
            if (Core.Active("secret_admirer")) __result = Mathf.Min(100, RNG.MultiplyAndRound(__result, 1.5));
        }
    }

    [HarmonyPatch(typeof(ReactorHelper), "GetGeneration")]
    internal static class ReactorGeneration
    {
        [HarmonyPostfix]
        private static void Postfix(ref int __result)
        {
            if (Core.Active("makeshift_reactor")) __result += __result / 2;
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
            if (__0 == "nicotine_addiction" && Core.Active3("nicotine_addiction"))
                return false;
            if (__0 == "alcohol_addiction" && Core.Active3("alcohol_addiction"))
                return false;
            if (__0 == "narcotic_addiction" && Core.Active3("narcotic_addiction"))
                return false;
            return true;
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

    [HarmonyPatch(typeof(DebrisHelper), "CanClearWithTool")]
    internal static class HoarderTools
    {
        private static readonly Dictionary<string, string> ExtraRewards =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "screwdriver", "scrap_metal" },
                { "flashlight", "common_electronic" }
            };

        [HarmonyPrefix]
        private static void Prefix(GameItem tool, GameItem pile)
        {
            if (!Core.Active("hoarder") || tool == null || pile == null)
                return;
            if (pile.identifier != "debris_pile2")
                return;
            Dictionary<string, string> rewards =
                ModReflect.GetStatic<Dictionary<string, string>>(typeof(DebrisHelper), "TOOL_REWARDS");
            foreach (KeyValuePair<string, string> pair in ExtraRewards)
            {
                if (!rewards.ContainsKey(pair.Key))
                    rewards.Add(pair.Key, pair.Value);
            }
        }

        internal static void Sync()
        {
            if (!Core.Active("hoarder"))
                Remove();
        }

        internal static void Remove()
        {
            Dictionary<string, string> rewards;
            try
            {
                rewards = ModReflect.GetStatic<Dictionary<string, string>>(typeof(DebrisHelper), "TOOL_REWARDS");
            }
            catch (Exception)
            {
                return;
            }
            if (rewards == null)
                return;
            foreach (string id in ExtraRewards.Keys)
                rewards.Remove(id);
        }
    }
}
