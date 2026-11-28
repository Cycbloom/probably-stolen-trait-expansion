using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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
        private static bool Prefix(GameItem __0, StartingPerk __1, out Removal __state)
        {
            __state = pendingRemoval;
            pendingRemoval = null;
            int cost = RankedRemovalCost(__1.id);
            if (cost <= 0) return true;
            if (MindReprogrammerHelper.GetCharge(__0) < cost) return false;

            pendingRemoval = new Removal(__1.id, cost);
            return true;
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
            if (!Catalog.ByBase.TryGetValue(id, out rank))
                return 0;
            if (Core.Active3(id))
                return Math.Abs(rank.ThirdCost);
            return Core.Active(id) ? Math.Abs(rank.Original.cost + rank.Delta) : 0;
        }

        private static int ResolveCost(int originalCost, StartingPerk perk)
        {
            if (IsRemoving(perk.id)) return pendingRemoval.Cost;

            int rankedCost = RankedRemovalCost(perk.id);
            return rankedCost > 0 ? rankedCost : originalCost;
        }

        [HarmonyPatch(typeof(MindReprogrammerHelper), "GetCost")]
        private static class GetCost
        {
            [HarmonyPostfix]
            private static void Postfix(StartingPerk __0, ref int __result)
            {
                __result = ResolveCost(__result, __0);
            }
        }

        [HarmonyPatch]
        private static class CostReads
        {
            [HarmonyTargetMethods]
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return ModReflect.Target(typeof(MindReprogrammerHelper), "Apply");
                yield return ModReflect.Target(typeof(MindReprogrammerHelper), "CanApply");
                yield return ModReflect.Target(typeof(MindReprogrammerHelper), "RebuildList");
            }

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
            {
                var body = new List<CodeInstruction>(instructions);
                var getCost = AccessTools.Method(typeof(MindReprogrammerHelper), "GetCost");
                var reads = body.FindAllIndex(code => code.Calls(getCost));
                if (reads.Count != 1)
                    throw new InvalidOperationException("Unexpected Mind Reprogrammer price read in " + __originalMethod.Name);

                int index = reads[0];
                var read = body[index - 1];
                // Apply reads the price after removing the base perk and its saved rank. Keep the
                // pre-removal price at the call site even if the JIT inlines the vanilla GetCost.
                if (__originalMethod.Name == "RebuildList")
                {
                    var row = body[index - 2];
                    var field = read.operand as FieldInfo;
                    if (!row.IsLdloc() || read.opcode != OpCodes.Ldfld || field == null || field.FieldType != typeof(StartingPerk))
                        throw new InvalidOperationException("Unexpected Mind Reprogrammer price row.");
                    body.Insert(index + 1, new CodeInstruction(row.opcode, row.operand));
                    index++;
                }
                else if (read.opcode != OpCodes.Ldarg_1)
                {
                    throw new InvalidOperationException("Unexpected Mind Reprogrammer price argument.");
                }

                body.Insert(index + 1, new CodeInstruction(read.opcode, read.operand));
                body.Insert(index + 2, CodeInstruction.Call(typeof(RankedMindReprogrammer), "ResolveCost"));
                return body;
            }
        }
    }
}
