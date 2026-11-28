using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace TraitRanks
{
    [HarmonyPatch(typeof(MindReprogrammerHelper), "RebuildList")]
    internal static class MindRankUpgrades
    {
        private static readonly HashSet<string> Upgradeable = new HashSet<string>(StringComparer.Ordinal)
        {
            "diplomatic", "intimidating", "proficient_scavenger", "careful_scavenger"
        };

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var body = new List<CodeInstruction>(instructions);
            var space = AccessTools.Method(typeof(CustomUIBuilder), "AddFlexibleSpace");
            var getCost = AccessTools.Method(typeof(MindReprogrammerHelper), "GetCost");
            var spaces = body.FindAllIndex(code => code.Calls(space));
            var costCalls = body.FindAllIndex(code => code.Calls(getCost));
            if (spaces.Count != 1 || costCalls.Count != 1 || body[spaces[0] + 1].opcode != OpCodes.Pop ||
                !body[spaces[0] - 1].IsLdloc() || !body[costCalls[0] - 2].IsLdloc() ||
                body[costCalls[0] - 1].opcode != OpCodes.Ldfld ||
                ((FieldInfo)body[costCalls[0] - 1].operand).FieldType != typeof(StartingPerk))
                throw new InvalidOperationException("Unexpected Mind Reprogrammer trait row layout.");

            var builder = body[spaces[0] - 1];
            var row = body[costCalls[0] - 2];
            var definition = body[costCalls[0] - 1];
            body.InsertRange(spaces[0] + 2, new[]
            {
                new CodeInstruction(builder.opcode, builder.operand),
                new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(MindReprogrammerHelper), "openItem")),
                new CodeInstruction(row.opcode, row.operand),
                new CodeInstruction(definition.opcode, definition.operand),
                CodeInstruction.Call(typeof(MindRankUpgrades), "AddUpgradeButton")
            });
            return body;
        }

        private static void AddUpgradeButton(CustomUIBuilder builder, GameItem item, StartingPerk definition)
        {
            StartingPerk marker;
            int cost;
            if (!TryGetUpgrade(definition, out marker, out cost)) return;

            string level = Core.Active(definition.id) ? "III" : "II";
            string text = (Core.Chinese ? "升级 " : "Upgrade ") + level + " (" + cost + ")";
            int cooldown = MindReprogrammerHelper.GetCooldown(item);
            int charge = MindReprogrammerHelper.GetCharge(item);
            string tooltip = marker.GetLocalizedDescription();
            if (cooldown > 0)
                tooltip += Core.Chinese ? "\n冷却剩余 " + cooldown + " 天。" : "\nCooldown: " + cooldown + " days.";
            else if (charge < cost)
                tooltip += Core.Chinese ? "\n充能不足。" : "\nNot enough charge.";

            builder.AddButton(text, () => ApplyUpgrade(item, definition, marker)).WithTooltip(tooltip);
            if (builder.Last != null)
                builder.Last.SetFixedWidth(Core.Chinese ? 104f : 132f).SetInteractable(cooldown <= 0 && charge >= cost);
        }

        private static bool TryGetUpgrade(StartingPerk definition, out StartingPerk marker, out int cost)
        {
            marker = null;
            cost = 0;
            string id = definition.id;
            Rank rank;
            if (!definition.mindEditable || !Upgradeable.Contains(id) || !Catalog.ByBase.TryGetValue(id, out rank) ||
                !StartingPerk.IsPerkActive(id))
                return false;

            if (Core.Active3(id)) return false;
            if (Core.Active(id))
            {
                marker = rank.Marker3;
                cost = rank.Delta3 ?? 0;
            }
            else
            {
                marker = rank.Marker;
                cost = rank.Delta;
            }
            return marker != null && cost > 0;
        }

        private static void ApplyUpgrade(GameItem item, StartingPerk definition, StartingPerk expectedMarker)
        {
            if (item != ModReflect.GetStatic<GameItem>(typeof(MindReprogrammerHelper), "openItem")) return;

            StartingPerk marker;
            int cost;
            if (TryGetUpgrade(definition, out marker, out cost) && ReferenceEquals(expectedMarker, marker) &&
                MindReprogrammerHelper.GetCooldown(item) <= 0)
            {
                int charge = MindReprogrammerHelper.GetCharge(item);
                if (charge >= cost)
                {
                    item.ModifyTag(MindReprogrammerHelper.CHARGE_INT, tag => tag.Enable().SetInt(charge - cost), true);
                    item.ModifyTag(MindReprogrammerHelper.COOLDOWN_DAYS_INT, tag => tag.Enable().SetInt(
                        cost * MindReprogrammerHelper.COOLDOWN_DAYS_PER_CHARGE), false);
                    SetUpgradeMarker(PlayerStore.Instance.startingPerks, Catalog.ByBase[definition.id], marker);
                    AudioManager.Instance.Play2("turbo");
                }
            }
            ModReflect.CallStatic(typeof(MindReprogrammerHelper), "RebuildList");
        }

        private static StartingPerk CurrentRankDefinition(Rank rank, StartingPerk definition)
        {
            if (Core.Active3(rank.Id)) return rank.Third;
            return Core.Active(rank.Id) ? rank.Upgrade : definition;
        }

        private static void SetUpgradeMarker(List<StartingPerk> perks, Rank rank, StartingPerk marker)
        {
            perks.RemoveAll(perk => perk.id == rank.SaveId || perk.id == rank.SaveId3);
            perks.Add(marker);
        }

        [HarmonyPatch(typeof(MindReprogrammerHelper), "AttachPerkTooltip")]
        private static class Tooltip
        {
            [HarmonyPrefix]
            private static void Prefix(ref StartingPerk __1)
            {
                Rank rank;
                if (Catalog.ByBase.TryGetValue(__1.id, out rank))
                    __1 = CurrentRankDefinition(rank, __1);
            }
        }

        [HarmonyPatch(typeof(MindReprogrammerHelper), "AddPerkIcon")]
        private static class Icon
        {
            [HarmonyPostfix]
            private static void Postfix(CustomUIBuilder __0, StartingPerk __1, bool __2)
            {
                Rank rank;
                if (!__2 || !Catalog.ByBase.TryGetValue(__1.id, out rank) || __0.Last == null || __0.Last.Rect == null)
                    return;

                CalendarRankBadges.AddBadge(__0.Last.Rect, rank, CurrentRankDefinition(rank, __1), null);
            }
        }
    }
}
