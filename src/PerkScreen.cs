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
                return Loc.Get("ui_upgrade_cost_free");
            int points = System.Math.Abs(delta);
            string key = (delta < 0 ? "ui_upgrade_cost_less_" : "ui_upgrade_cost_more_") +
                (points == 1 ? "one" : "many");
            return Loc.Get(key, points);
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
        private static readonly Color32 RankText = new Color32(188, 218, 220, 255);
        private static readonly Color32 Ink = new Color32(27, 31, 35, 255);

        [HarmonyPostfix]
        private static void Postfix(RectTransform __0, StartingPerk __1, bool __4,
            NewGamePerksFrame ___frame, bool ___firstRun)
        {
            Rank rank;
            if (__0.childCount == 0 || !Catalog.ByBase.TryGetValue(__1.id, out rank))
                return;

            Transform slot = __0.GetChild(__0.childCount - 1);
            if (__4 || ___firstRun)
            {
                DrawBadge(___frame, slot, rank, __1);
                return;
            }

            StartingPerk current = NewGameData.Instance.startingPerks.Find(perk => perk.id == rank.Id);
            StartingPerk next = GetNextRank(rank, current);
            if (next == null)
            {
                DrawBadge(___frame, slot, rank, current);
                return;
            }

            DrawBadge(___frame, slot, rank, next);
            slot.GetComponent<CanvasGroup>().alpha = 1f;
            Image background = slot.GetComponent<Image>();
            Image icon = slot.Find("icon").GetComponent<Image>();
            icon.color = NewGameStyle.PerkColor(next.type);

            WildNetworkSlot target = slot.GetComponent<WildNetworkSlot>();
            StartingPerk preview = ReferenceEquals(next, rank.Third) ? rank.Preview3 : rank.Preview;
            target.onClick = ignored => Upgrade(current, next);
            target.onHover = (ignored, inside) =>
            {
                if (!NewGamePerksUI.IsOpen)
                    return;
                background.sprite = inside ? ___frame.perkSlotHover : ___frame.perkSlotNormal;
                if (inside)
                    ModReflect.CallStatic(typeof(NewGamePerksUI), "ShowTooltip", preview, null);
                else
                    ModReflect.CallStatic(typeof(NewGamePerksUI), "HideTooltip");
            };
        }

        private static StartingPerk GetNextRank(Rank rank, StartingPerk current)
        {
            if (current == null || ReferenceEquals(current, rank.Third))
                return null;
            if (ReferenceEquals(current, rank.Upgrade))
                return rank.HasThird ? rank.Third : null;
            return rank.Upgrade;
        }

        internal static string LevelLabel(Rank rank, StartingPerk perk)
        {
            if (rank == null || perk == null)
                return "I";
            if (ReferenceEquals(perk, rank.Third))
                return "III";
            return ReferenceEquals(perk, rank.Upgrade) ? "II" : "I";
        }

        private static void DrawBadge(NewGamePerksFrame frame, Transform slot, Rank rank, StartingPerk perk)
        {
            string text = LevelLabel(rank, perk);
            float width = text == "I" ? 16 : 24;
            RectTransform badge = NewGameUIElements.NewRect(slot, "traitranks_badge", 60 - width, 3, width, 16);
            Image background = badge.gameObject.AddComponent<Image>();
            background.raycastTarget = false;
            TextMeshProUGUI label = NewGameUIElements.NewText(frame, badge, "rank", 0, 0, width, 16,
                FontLoader.FontRole.Lubrifont, 12, RankText, TextAlignmentOptions.Center, false);
            label.text = text;
            StyleBadge(rank, perk, background, label);
        }

        internal static void StyleBadge(Rank rank, StartingPerk perk, Image background, TMP_Text label)
        {
            bool highest = rank != null && perk != null &&
                ReferenceEquals(perk, rank.HasThird ? rank.Third : rank.Upgrade);
            background.color = highest ? Gold : Ink;
            label.color = highest ? Ink : RankText;
        }

        private static void Upgrade(StartingPerk current, StartingPerk next)
        {
            if (!NewGamePerksUI.IsOpen)
                return;
            List<StartingPerk> selected = NewGameData.Instance.startingPerks;
            int index = selected.IndexOf(current);
            if (index < 0)
                return;

            selected[index] = next;
            NewGameUIElements.PlayClick();
            ModReflect.CallStatic(typeof(NewGamePerksUI), "HideTooltip");
            ModReflect.CallStatic(typeof(NewGamePerksUI), "Rebuild");
        }
    }

    [HarmonyPatch(typeof(AdvCalendarUIManager), "OnStatusButtonClicked")]
    internal static class CalendarRankBadges
    {
        private const string BadgeName = "traitranks_status_badge";

        [HarmonyPostfix]
        private static void Postfix(AdvCalendarUIManager __instance)
        {
            Transform container = __instance.activePerksContainer.transform;
            foreach (Transform slot in container)
            {
                StartingPerkElement element = slot.GetComponent<StartingPerkElement>();
                if (element == null || slot.Find(BadgeName) != null)
                    continue;

                Rank rank = GetBadgeRank(element.perk);
                if (rank != null)
                    AddBadge(slot, rank, element.perk, __instance.currentCreditTMP);
            }
        }

        private static Rank GetBadgeRank(StartingPerk perk)
        {
            Rank rank;
            return perk != null && perk.id != null && Catalog.ByBase.TryGetValue(perk.id, out rank) ? rank : null;
        }

        internal static void AddBadge(Transform slot, Rank rank, StartingPerk perk, TMP_Text fontSource)
        {
            var badge = new GameObject(BadgeName, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)badge.transform;
            rect.SetParent(slot, false);
            rect.anchorMin = new Vector2(0.56f, 0.67f);
            rect.anchorMax = new Vector2(0.98f, 0.98f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image background = badge.GetComponent<Image>();
            background.raycastTarget = false;

            var text = new GameObject("rank", typeof(RectTransform), typeof(TextMeshProUGUI));
            var textRect = (RectTransform)text.transform;
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            TextMeshProUGUI label = text.GetComponent<TextMeshProUGUI>();
            if (fontSource != null)
                label.font = fontSource.font;
            label.text = PerkBadge.LevelLabel(rank, perk);
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 6;
            label.fontSizeMax = 18;
            label.raycastTarget = false;
            PerkBadge.StyleBadge(rank, perk, background, label);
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
                if (perk == null) continue;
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
                    ? rank.Upgrade : WithRegisteredIcon(perk));
            }
            return display;
        }

        private static StartingPerk WithRegisteredIcon(StartingPerk perk)
        {
            // Saved perks omit iconKey. Restore it for display without modifying the saved perk.
            if (!string.IsNullOrEmpty(perk.iconKey))
                return perk;

            StartingPerk registered = StartingPerkList.GetModPerk(perk.id);
            if (registered == null || string.IsNullOrEmpty(registered.iconKey))
                return perk;

            return new StartingPerk
            {
                id = perk.id,
                cost = perk.cost,
                maxSlot = perk.maxSlot,
                incompatiblePerks = perk.incompatiblePerks,
                type = perk.type,
                mindEditable = perk.mindEditable,
                rawName = perk.rawName,
                rawDescription = perk.rawDescription,
                source = perk.source,
                iconKey = registered.iconKey,
                nameProvider = perk.nameProvider,
                descriptionProvider = perk.descriptionProvider
            };
        }
    }
}
