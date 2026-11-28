using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace TraitRanks
{
    [HarmonyPatch]
    internal static class HoarderDebris
    {
        private const string RankTag = Core.Id + ".starting_debris_rank";

        [ThreadStatic]
        private static int placingRank;

        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return ModReflect.Target(typeof(StartingPerkContent), "HandleNewGamePerkBeforeItems");
            yield return ModReflect.Target(typeof(DebrisHelper), "PlaceHoarderPiles");
            yield return ModReflect.Target(typeof(DebrisHelper), "OnNight");
            yield return ModReflect.Target(typeof(DebrisHelper), "CanClearWithTool");
            yield return ModReflect.Target(typeof(DebrisHelper), "ClearWithTool");
            yield return ModReflect.Target(typeof(DebrisHelper), "CreateTooltip");
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var body = new List<CodeInstruction>(instructions);
            string method = __originalMethod.Name;
            switch (method)
            {
                case "HandleNewGamePerkBeforeItems":
                    var place = AccessTools.Method(typeof(DebrisHelper), "PlaceHoarderPiles");
                    var placeCalls = body.FindAllIndex(code => code.Calls(place));
                    if (placeCalls.Count != 1)
                        throw new InvalidOperationException("Unexpected new-game debris placement.");
                    body[placeCalls[0]].operand = AccessTools.Method(typeof(HoarderDebris), "PlaceStartingPiles");
                    break;
                case "PlaceHoarderPiles":
                    var itemFactory = AccessTools.Method(typeof(DirectoryMaster), "Item", new[] { typeof(string), typeof(bool) });
                    var creations = body.FindAllIndex(code => code.Calls(itemFactory));
                    if (creations.Count != 3)
                        throw new InvalidOperationException("Unexpected number of starting debris piles.");
                    for (int i = creations.Count - 1; i >= 0; i--)
                        body.Insert(creations[i] + 1, CodeInstruction.Call(typeof(HoarderDebris), "MarkStartingPile"));
                    break;
                case "OnNight":
                    ApplyNightLimits(body);
                    break;
                case "CreateTooltip":
                    ApplyToolRequirements(body, 1);
                    var limits = body.FindAllIndex(code => code.LoadsConstant(10L));
                    if (limits.Count != 2)
                        throw new InvalidOperationException("Unexpected debris tooltip limits.");
                    for (int i = limits.Count - 1; i >= 0; i--)
                        InsertPileCall(body, limits[i], new CodeInstruction(OpCodes.Ldarg_1), "ProgressLimit");
                    break;
                default:
                    ApplyToolRequirements(body, method == "ClearWithTool" ? 2 : 1);
                    break;
            }
            return body;
        }

        private static void ApplyNightLimits(List<CodeInstruction> body)
        {
            var advance = AccessTools.Method(typeof(DebrisHelper), "Advance");
            var advances = body.FindAllIndex(code => code.Calls(advance));
            var limits = body.FindAllIndex(code => code.LoadsConstant(10L));
            if (advances.Count != 2 || limits.Count != 4 || advances[0] >= limits[0] ||
                limits[1] >= advances[1] || advances[1] >= limits[2] ||
                !body[advances[0] - 1].IsLdloc() || !body[advances[1] - 1].IsLdloc())
                throw new InvalidOperationException("Unexpected nightly debris progress limits.");

            // Each pile supplies both the report denominator and the clear threshold.
            for (int i = limits.Count - 1; i >= 0; i--)
            {
                var loadPile = body[advances[i / 2] - 1];
                InsertPileCall(body, limits[i], new CodeInstruction(loadPile.opcode, loadPile.operand), "ProgressLimit");
            }
        }

        private static void ApplyToolRequirements(List<CodeInstruction> body, int expected)
        {
            var field = AccessTools.Field(typeof(DebrisHelper), "TOOL_REWARDS");
            var reads = body.FindAllIndex(code => code.opcode == OpCodes.Ldsfld && Equals(code.operand, field));
            if (reads.Count != expected)
                throw new InvalidOperationException("Unexpected debris tool requirements.");
            for (int i = reads.Count - 1; i >= 0; i--)
                InsertPileCall(body, reads[i], new CodeInstruction(OpCodes.Ldarg_1), "ToolRewards");
        }

        private static void InsertPileCall(List<CodeInstruction> body, int index, CodeInstruction loadPile, string method)
        {
            body.Insert(index + 1, loadPile);
            body.Insert(index + 2, CodeInstruction.Call(typeof(HoarderDebris), method));
        }

        private static void PlaceStartingPiles()
        {
            int previousRank = placingRank;
            placingRank = Core.Active3("hoarder") ? 3 : (Core.Active("hoarder") ? 2 : 0);
            try
            {
                DebrisHelper.PlaceHoarderPiles();
            }
            finally
            {
                placingRank = previousRank;
            }
        }

        private static GameItem MarkStartingPile(GameItem item)
        {
            if (placingRank != 0 && item != null)
                item.ModifyTag(RankTag, state => state.Enable().SetInt(placingRank), false);
            return item;
        }

        internal static bool IsRankedStartingPile(GameItem pile)
        {
            int rank = pile == null ? 0 : pile.ReadTagInt(RankTag);
            return rank == 2 || rank == 3;
        }

        private static int ProgressLimit(int original, GameItem pile)
        {
            int rank = pile.ReadTagInt(RankTag);
            if (rank == 3) return 20;
            if (rank == 2) return 15;
            return original;
        }

        private static Dictionary<string, string> ToolRewards(Dictionary<string, string> original, GameItem pile)
        {
            int rank = pile.ReadTagInt(RankTag);
            if (rank != 2 && rank != 3) return original;

            var rewards = new Dictionary<string, string>(original, original.Comparer);
            if (!rewards.ContainsKey("screwdriver"))
                rewards.Add("screwdriver", "scrap_metal");
            if (rank == 3 && !rewards.ContainsKey("flashlight"))
                rewards.Add("flashlight", "common_electronic");
            return rewards;
        }
    }

    [HarmonyPatch]
    internal static class ExtraDebrisTools
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return ModReflect.Target(typeof(ToolDirectory), "CreateScrewdriver");
            yield return ModReflect.Target(typeof(MiscItemDirectory), "Flashlight");
        }

        [HarmonyPostfix]
        private static void Postfix(GameItem __result)
        {
            if (__result != null)
                DebrisHelper.InitClearingTool(__result);
        }
    }

    internal static class GarbageServiceCompatibility
    {
        private const string ModId = "hxl_garbage_service";
        private static readonly Harmony Harmony = new Harmony(Core.Id + ".garbage_service");
        private static MethodInfo toolPatch;
        private static MethodInfo rewardPatch;

        internal static void AssetsLoaded(LoadedMod partner)
        {
            if (partner == null || !partner.IsEnabled || partner.Manifest == null || partner.Manifest.ID != ModId ||
                partner.Assembly == null || toolPatch != null || rewardPatch != null)
                return;

            try
            {
                var toolType = partner.Assembly.GetType("HeXiaoLu.GarbageService.ToolClearPatch");
                var rewardType = partner.Assembly.GetType("HeXiaoLu.GarbageService.RewardBoostPatch");
                var tool = toolType == null ? null : AccessTools.Method(toolType, "Prefix", new[] { typeof(GameItem), typeof(GameItem) });
                var reward = rewardType == null ? null : AccessTools.Method(rewardType, "Postfix", new[] { typeof(object[]) });
                if (tool == null || !tool.IsStatic || tool.ReturnType != typeof(bool) ||
                    reward == null || !reward.IsStatic || reward.ReturnType != typeof(void))
                {
                    Core.Log.Warning("Garbage Service compatibility targets have changed. Compatibility patches were skipped.");
                    return;
                }

                Harmony.Patch(tool, prefix: new HarmonyMethod(typeof(GarbageServiceCompatibility), "GuardToolClear"));
                toolPatch = tool;
                Harmony.Patch(reward, prefix: new HarmonyMethod(typeof(GarbageServiceCompatibility), "GuardClearReward"));
                rewardPatch = reward;
            }
            catch (Exception ex)
            {
                Remove();
                Core.Log.Warning("Garbage Service compatibility could not be applied: " + ex.Message);
            }
        }

        internal static void Remove()
        {
            if (toolPatch != null)
                Harmony.Unpatch(toolPatch, AccessTools.Method(typeof(GarbageServiceCompatibility), "GuardToolClear"));
            if (rewardPatch != null)
                Harmony.Unpatch(rewardPatch, AccessTools.Method(typeof(GarbageServiceCompatibility), "GuardClearReward"));
            toolPatch = null;
            rewardPatch = null;
        }

        private static bool GuardToolClear(GameItem __1, ref bool __result)
        {
            if (!HoarderDebris.IsRankedStartingPile(__1)) return true;

            // Ask the partner's prefix to run the game's ranked tool clearing instead.
            __result = true;
            return false;
        }

        private static bool GuardClearReward(object[] __0)
        {
            return __0 == null || __0.Length == 0 || !HoarderDebris.IsRankedStartingPile(__0[0] as GameItem);
        }
    }
}
