using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TraitRanks
{
    public sealed class Core : IMod
    {
        internal const string Id = "traitranks";
        internal static ModLog Log;
        internal static bool Chinese
        {
            get
            {
                string code = LocHelper.GetCurrentLocaleCode();
                return code != null && code.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            }
        }

        public void Init(ModManifest manifest)
        {
            Log = new ModLog(manifest);
        }

        public void OnEnable()
        {
            var originals = new Dictionary<string, StartingPerk>(StringComparer.Ordinal);
            foreach (StartingPerk perk in StartingPerkList.AllPerkDefinitions())
                originals.Add(perk.id, perk);

            foreach (Rank rank in Catalog.All)
            {
                StartingPerk original;
                if (!originals.TryGetValue(rank.Id, out original))
                {
                    Log.Warning("Missing original starting perk: " + rank.Id);
                    continue;
                }

                int total = original.cost + rank.Delta;
                var tone = total < 0 ? StartingPerk.StartingPerkType.NEGATIVE : original.type;
                int slots = original.maxSlot + (rank.Id == "colorful_character" ? 2 : 0);
                rank.Original = original;
                ModHelper.AddStartingPerk(Id, rank.SaveId, total, tone,
                    () => original.GetLocalizedDisplayName() + " II",
                    () => original.GetLocalizedDescription() + "\n\nII · " + rank.Effect,
                    null, null, 0, false);
                rank.Marker = StartingPerkList.GetModPerk(rank.SaveId);
                rank.Upgrade = new StartingPerk
                {
                    id = original.id,
                    cost = total,
                    type = tone,
                    maxSlot = slots,
                    incompatiblePerks = original.incompatiblePerks,
                    nameProvider = rank.Marker.nameProvider,
                    descriptionProvider = rank.Marker.descriptionProvider
                };
                rank.Preview = new StartingPerk
                {
                    id = original.id,
                    cost = total,
                    type = tone,
                    nameProvider = rank.Marker.nameProvider,
                    descriptionProvider = () => UiText.UpgradeCost(rank.Delta) + "\n\n" + rank.Effect
                };
                Catalog.ByBase.Add(rank.Id, rank);
                Catalog.BySave.Add(rank.SaveId, rank);
            }
            Log.Log("Registered " + Catalog.ByBase.Count + " starting perk upgrades.");
        }

        public void OnDisable()
        {
            ModHelper.RemoveStartingPerks(Id);
            HoarderTools.Remove();
            Catalog.ByBase.Clear();
            Catalog.BySave.Clear();
        }

        internal static bool Active(string id)
        {
            Rank rank;
            if (!Catalog.ByBase.TryGetValue(id, out rank))
                return false;

            PlayerStore store = PlayerStore.Instance;
            if (store.startingPerks == null)
                return false;

            bool hasBase = false;
            bool hasUpgrade = false;
            foreach (StartingPerk perk in store.startingPerks)
            {
                hasBase |= perk.id == id;
                hasUpgrade |= perk.id == rank.SaveId;
                if (hasBase && hasUpgrade)
                    return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "StartNewGame")]
    internal static class StoreRanks
    {
        private sealed class Selection
        {
            internal NewGameData Data;
            internal List<StartingPerk> Original;
        }

        [HarmonyPrefix]
        private static void Prefix(out Selection __state)
        {
            __state = null;
            NewGameData data = NewGameData.Instance;
            if (data == null)
                return;

            var saved = new List<StartingPerk>(data.startingPerks.Count);
            bool changed = false;
            foreach (StartingPerk perk in data.startingPerks)
            {
                Rank rank;
                if (Catalog.ByBase.TryGetValue(perk.id, out rank) && ReferenceEquals(perk, rank.Upgrade))
                {
                    saved.Add(rank.Original);
                    saved.Add(rank.Marker);
                    changed = true;
                }
                else
                {
                    saved.Add(perk);
                }
            }
            if (!changed)
                return;

            __state = new Selection { Data = data, Original = data.startingPerks };
            data.startingPerks = saved;
        }

        [HarmonyFinalizer]
        private static void Finalizer(Selection __state)
        {
            if (__state != null)
                __state.Data.startingPerks = __state.Original;
        }
    }

    [HarmonyPatch(typeof(StartingPerk), "RemovePerk")]
    internal static class RemoveRank
    {
        [HarmonyPostfix]
        private static void Postfix(string __0)
        {
            Rank rank;
            if (Catalog.ByBase.TryGetValue(__0, out rank) && !Core.Active(rank.Id))
                PlayerStore.Instance.startingPerks.RemoveAll(perk => perk.id == rank.SaveId);
        }
    }
}
