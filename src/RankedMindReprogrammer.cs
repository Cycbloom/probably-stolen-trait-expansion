using System;
using HarmonyLib;

namespace TraitRanks
{
    [HarmonyPatch(typeof(MindReprogrammerHelper), "Apply")]
    internal static class RankedMindReprogrammer
    {
        private sealed class Removal
        {
            internal readonly string Id;
            internal readonly int Cost;

            internal Removal(string id, int cost)
            {
                Id = id;
                Cost = cost;
            }
        }

        [ThreadStatic]
        private static Removal pendingRemoval;

        [HarmonyPrefix]
        private static void Prefix(StartingPerk __1, out Removal __state)
        {
            __state = pendingRemoval;
            pendingRemoval = null;
            int cost = RankedRemovalCost(__1.id);
            if (cost > 0)
                pendingRemoval = new Removal(__1.id, cost);
        }

        [HarmonyFinalizer]
        private static void Finalizer(Removal __state)
        {
            pendingRemoval = __state;
        }

        internal static bool IsRemoving(string id)
        {
            return pendingRemoval != null && pendingRemoval.Id == id;
        }

        private static int RankedRemovalCost(string id)
        {
            Rank rank;
            if (id != "nicotine_addiction" && id != "narcotic_addiction" && id != "alcohol_addiction")
                return 0;
            if (!Catalog.ByBase.TryGetValue(id, out rank))
                return 0;
            if (Core.Active3(id))
                return Math.Abs(rank.ThirdCost);
            return Core.Active(id) ? Math.Abs(rank.Original.cost + rank.Delta) : 0;
        }

        [HarmonyPatch(typeof(MindReprogrammerHelper), "GetCost")]
        private static class GetCost
        {
            [HarmonyPostfix]
            private static void Postfix(StartingPerk __0, ref int __result)
            {
                // Vanilla reads the cost again after removing the perk and its saved rank.
                if (IsRemoving(__0.id))
                {
                    __result = pendingRemoval.Cost;
                    return;
                }

                int cost = RankedRemovalCost(__0.id);
                if (cost > 0)
                    __result = cost;
            }
        }
    }
}
