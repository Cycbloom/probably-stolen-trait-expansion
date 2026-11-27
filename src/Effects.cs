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
            if (Core.Active("saving")) store.playerCash += 75;
            if (Core.Active("bad_lease")) store.rentValue += 20;
            if (Core.Active("prime_real_estate")) store.rentValue += 25;
            if (Core.Active("working_pipes")) store.playerCash += 150;
            if (Core.Active("convict")) StoreReputation.ModReputationRaw("FACTION_SECURITY", -15);
            if (Core.Active("model_citizen")) StoreReputation.ModReputationRaw("FACTION_SECURITY", 15);
            if (Core.Active("sycophant")) StoreReputation.ModReputationRaw("FACTION_UPPER_LEVEL", 8);
            if (Core.Active("revolution_sympathizer")) StoreReputation.ModReputationRaw("FACTION_REVOLUTION", 5);
            if (Core.Active("known_snitch"))
            {
                StoreReputation.ModReputationRaw("FACTION_REVOLUTION", -5);
                StoreReputation.ModReputationRaw("FACTION_BLACK_MARKET", -5);
            }
            int connections = Core.Active("well_connected") ? 8 : 0;
            if (Core.Active("public_enemy")) connections -= 8;
            if (connections != 0)
            {
                foreach (StoreReputation faction in store.storeReputations)
                    faction.ModReputationRaw(connections);
            }

            if (Core.Active("lucky")) store.healthData.luck += 10;
            if (Core.Active("unlucky")) store.healthData.luck -= 10;
            if (Core.Active("maimed")) store.playerCash -= 100;
            if (Core.Active("banned_commissary")) store.playerCash -= 100;
            if (Core.Active("illiterate")) store.playerCash -= 75;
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
                case "DEBRIS_REMOVAL_SERVICE":
                    if (Core.Active("hoarder")) __instance.cost += 25;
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
}
