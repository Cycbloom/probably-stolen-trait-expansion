using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TraitRanks
{
    internal static class UiText
    {
        internal static string UpgradeCost(int delta)
        {
            if (delta == 0)
                return Core.Chinese ? "升级不额外消耗天赋点。" : "The upgrade costs no extra trait points.";
            int points = System.Math.Abs(delta);
            if (Core.Chinese)
                return (delta < 0 ? "升级额外获得 " : "升级额外消耗 ") + points + " 点天赋点。";
            return (delta < 0 ? "Upgrade grants " : "Upgrade costs ") + points + " extra trait " +
                (points == 1 ? "point." : "points.");
        }
    }

    [HarmonyPatch(typeof(NewGamePerksUI), "Rebuild")]
    internal static class HideStandaloneUpgrades
    {
        [HarmonyPrefix]
        private static void Prefix(List<StartingPerk> ___sorted)
        {
            ___sorted.RemoveAll(perk =>
                Catalog.BySave.ContainsKey(perk.id) || Catalog.BySave3.ContainsKey(perk.id));
        }
    }

    [HarmonyPatch(typeof(NewGamePerksUI), "BuildSlot")]
    internal static class PerkBadge
    {
        private static readonly Color32 Gold = new Color32(255, 211, 123, 255);
        private static readonly Color32 Ink = new Color32(27, 31, 35, 255);

        [HarmonyPostfix]
        private static void Postfix(RectTransform __0, StartingPerk __1, bool __4,
            NewGamePerksFrame ___frame)
        {
            Rank rank;
            if (__0.childCount == 0 ||
                (!Catalog.ByBase.TryGetValue(__1.id, out rank) && __1.id != Catalog.AlertId))
                return;

            Transform slot = __0.GetChild(__0.childCount - 1);
            if (!__4 || rank == null)
            {
                DrawBadge(___frame, slot, "I", 44, 3, 16, 16, false, false);
                return;
            }

            int level = ReferenceEquals(__1, rank.Third) ? 2
                : (ReferenceEquals(__1, rank.Upgrade) ? 1 : 0);
            if (level == 0)
                DrawBadge(___frame, slot, "I", 3, 3, 16, 16, false, false);

            string buttonText = level == 0 ? "II+" : (level == 1 ? (rank.HasThird ? "III+" : "II") : "III");
            GameObject button = DrawBadge(___frame, slot, buttonText, 29, 2, 32, 23, true, level > 0);
            WildNetworkSlot target = button.AddComponent<WildNetworkSlot>();
            target.id = rank.Id;
            target.onClick = ignored => Cycle(rank, __1);
            target.onHover = (ignored, inside) =>
            {
                if (!NewGamePerksUI.IsOpen)
                    return;
                if (inside)
                {
                    StartingPerk preview = level == 0
                        ? rank.Upgrade
                        : (level == 1 && rank.HasThird ? rank.Preview3 : rank.Upgrade);
                    ModReflect.CallStatic(typeof(NewGamePerksUI), "ShowTooltip", preview, null);
                }
                else
                {
                    ModReflect.CallStatic(typeof(NewGamePerksUI), "HideTooltip");
                }
            };
        }

        private static GameObject DrawBadge(NewGamePerksFrame frame, Transform slot, string text,
            float x, float y, float width, float height, bool clickable, bool filled)
        {
            RectTransform badge = NewGameUIElements.NewRect(slot, "traitranks_badge", x, y, width, height);
            Image background = badge.gameObject.AddComponent<Image>();
            background.raycastTarget = clickable;
            background.color = filled ? Gold : Ink;
            TextMeshProUGUI label = NewGameUIElements.NewText(frame, badge, "rank", 0, 0, width, height,
                FontLoader.FontRole.Lubrifont, clickable ? 17 : 12, filled ? Ink : Gold,
                TextAlignmentOptions.Center, false);
            label.text = text;
            return badge.gameObject;
        }

        private static void Cycle(Rank rank, StartingPerk current)
        {
            if (!NewGamePerksUI.IsOpen)
                return;
            List<StartingPerk> selected = NewGameData.Instance.startingPerks;
            int index = selected.IndexOf(current);
            if (index < 0)
                return;

            StartingPerk next;
            if (ReferenceEquals(current, rank.Original))
                next = rank.Upgrade;
            else if (ReferenceEquals(current, rank.Upgrade))
                next = rank.HasThird ? rank.Third : rank.Original;
            else
                next = rank.Original;
            selected[index] = next;
            NewGameUIElements.PlayClick();
            ModReflect.CallStatic(typeof(NewGamePerksUI), "HideTooltip");
            ModReflect.CallStatic(typeof(NewGamePerksUI), "Rebuild");
        }
    }

    [HarmonyPatch]
    internal static class RankedStatusDisplay
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return ModReflect.Target(typeof(AdvCalendarUIManager), "OnStatusButtonClicked");
            yield return ModReflect.Target(typeof(RunSummaryUI), "BuildOverview");
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                var field = instruction.operand as FieldInfo;
                if (instruction.opcode == OpCodes.Ldfld && field != null &&
                    field.DeclaringType == typeof(PlayerStore) && field.Name == "startingPerks")
                    yield return CodeInstruction.Call(typeof(RankedStatusDisplay), "ForDisplay");
            }
        }

        private static List<StartingPerk> ForDisplay(List<StartingPerk> perks)
        {
            var display = new List<StartingPerk>(perks.Count);
            foreach (StartingPerk perk in perks)
            {
                Rank rank;
                if (System.Array.IndexOf(Catalog.RetiredUpgradeIds, perk.id) >= 0 ||
                    Catalog.BySave.ContainsKey(perk.id) ||
                    Catalog.BySave3.ContainsKey(perk.id))
                    continue;
                if (Catalog.ByBase.TryGetValue(perk.id, out rank) && Core.Active3(rank.Id))
                {
                    display.Add(rank.Third);
                    continue;
                }
                display.Add(Catalog.ByBase.TryGetValue(perk.id, out rank) && Core.Active(rank.Id)
                    ? rank.Upgrade : perk);
            }
            return display;
        }
    }
}
