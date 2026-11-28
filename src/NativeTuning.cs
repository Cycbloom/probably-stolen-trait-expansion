using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace TraitRanks
{
    [HarmonyPatch]
    internal static class NativeTuning
    {
        private sealed class Change
        {
            internal readonly object Original;
            internal readonly object Upgraded;
            internal readonly string[] Ranks;

            internal Change(object original, object upgraded, params string[] ranks)
            {
                Original = original;
                Upgraded = upgraded;
                Ranks = ranks;
            }
        }

        private static readonly Dictionary<MethodBase, Change[]> Changes = new Dictionary<MethodBase, Change[]>
        {
            { ModReflect.Target(typeof(ScavHelper), "GetMaxScavAttempts"), new[]
                { new Change(2, 3, "proficient_scavenger", null),
                  new Change(2, 1, null, "careful_scavenger"),
                  new Change(7, 5, "degenerative_osteoarthritis") } },
            { ModReflect.Target(typeof(StartingPerkContent), "ConsumeUpgradeMaterial"), new[]
                { new Change(20, 30, "tinkerer") } },
            { ModReflect.Target(typeof(StartingPerkContent), "HandleWelfareProgram"), new[]
                { new Change(160, 240, "welfare_program", "welfare_program"),
                  new Change(120, 180, "welfare_program"), new Change(80, 120, "welfare_program"),
                  new Change(40, 60, "welfare_program"), new Change(3000, int.MaxValue, "welfare_program") } },
            { ModReflect.Target(typeof(StoreReputation), "OnItemTraded"), new[]
                { new Change(1.3300000429153442, 1.5, "diplomatic") } },
            { ModReflect.Target(typeof(BargainUIManager), "ComputeRepPer1000Credits"), new[]
                { new Change(1.33, 1.5, "diplomatic") } },
            { ModReflect.Target(typeof(StoreReputation), "ModReputation", new[] { typeof(double) }), new[]
                { new Change(0.5, 0.33, "blabbermouth"), new Change(1.25, 1.35, "sycophant") } },
            { ModReflect.Target(typeof(StoreClient), "ApplyBudgetModifier"), new[]
                { new Change(0.10000000149011612, 0.15, "sycophant", null) } },
            { ModReflect.Target(typeof(SecData), "CommitCrime"), new[]
                { new Change(0.6699999570846558, 0.5, "intimidating"),
                  new Change(1.3300000429153442, 1.5, "blabbermouth") } },
            { ModReflect.Target(typeof(NetworkUpgrade), "GetCost"), new[]
                { new Change(0.9f, 0.85f, "wild_favorite"), new Change(1.1f, 1.15f, "wild_bad_side") } },
            { ModReflect.Target(typeof(StoreService), "UpdateCost"), new[]
                { new Change(0.5, 0.3, "wild_favorite"), new Change(1.5, 1.75, "wild_bad_side") } },
            { ModReflect.Target(typeof(AugHelper), "OnGoodKill"), new[]
                { new Change(1.25, 1.375, "aug_menace") } },
            { ModReflect.Target(typeof(StoreClientManager), "HandleAugClient"), new[]
                { new Change(6, 3, null, null, "aug_menace", "aug_menace"),
                  new Change(8, 5, "aug_menace", "aug_menace") } }
        };

        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return Changes.Keys;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var body = new List<CodeInstruction>(instructions);
            var inserts = new Dictionary<int, List<CodeInstruction>>();
            foreach (Change change in Changes[__originalMethod])
            {
                var matches = body.FindAllIndex(code => IsConstant(code, change.Original));
                if (matches.Count != change.Ranks.Length)
                    throw new InvalidOperationException("Unexpected constant count in " + __originalMethod +
                        " for " + change.Original + ": " + matches.Count + ".");

                for (int i = 0; i < matches.Count; i++)
                {
                    if (change.Ranks[i] != null)
                        inserts.Add(matches[i], BuildChange(change, change.Ranks[i]));
                }
            }

            for (int i = 0; i < body.Count; i++)
            {
                yield return body[i];
                List<CodeInstruction> extra;
                if (inserts.TryGetValue(i, out extra))
                {
                    foreach (CodeInstruction instruction in extra)
                        yield return instruction;
                }
            }
        }

        private static List<CodeInstruction> BuildChange(Change change, string id)
        {
            var extra = new List<CodeInstruction> { new CodeInstruction(OpCodes.Ldstr, id) };
            if (change.Upgraded is int)
            {
                extra.Add(new CodeInstruction(OpCodes.Ldc_I4, (int)change.Upgraded));
                extra.Add(CodeInstruction.Call(typeof(NativeTuning), "ChooseInt"));
            }
            else if (change.Upgraded is float)
            {
                extra.Add(new CodeInstruction(OpCodes.Ldc_R4, (float)change.Upgraded));
                extra.Add(CodeInstruction.Call(typeof(NativeTuning), "ChooseFloat"));
            }
            else
            {
                extra.Add(new CodeInstruction(OpCodes.Ldc_R8, (double)change.Upgraded));
                extra.Add(CodeInstruction.Call(typeof(NativeTuning), "ChooseDouble"));
            }
            return extra;
        }

        private static bool IsConstant(CodeInstruction instruction, object value)
        {
            if (value is int) return instruction.LoadsConstant((long)(int)value);
            if (value is float) return instruction.opcode == OpCodes.Ldc_R4 && value.Equals(instruction.operand);
            return instruction.opcode == OpCodes.Ldc_R8 && value.Equals(instruction.operand);
        }

        private static int ChooseInt(int original, string rank, int upgraded)
        {
            if (rank == "proficient_scavenger" && Core.Active3(rank))
                return 4;
            return Core.Active(rank) ? upgraded : original;
        }

        private static float ChooseFloat(float original, string rank, float upgraded)
        {
            return Core.Active(rank) ? upgraded : original;
        }

        private static double ChooseDouble(double original, string rank, double upgraded)
        {
            return Core.Active(rank) ? upgraded : original;
        }
    }

    internal static class Instructions
    {
        internal static List<int> FindAllIndex(this List<CodeInstruction> body, Predicate<CodeInstruction> test)
        {
            var matches = new List<int>();
            for (int i = 0; i < body.Count; i++)
            {
                if (test(body[i]))
                    matches.Add(i);
            }
            return matches;
        }
    }

    [HarmonyPatch(typeof(StoreClientManager), "GetNormalCustomerCount")]
    internal static class CustomerTraffic
    {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var body = new List<CodeInstruction>(instructions);
            int clamp = body.FindIndex(code =>
            {
                var method = code.operand as MethodInfo;
                return code.opcode == OpCodes.Call && method != null && method.Name == "Clamp" &&
                    method.DeclaringType == typeof(UnityEngine.Mathf) && method.ReturnType == typeof(int);
            });
            if (clamp < 2 || !body[clamp - 2].LoadsConstant(0L) || !body[clamp - 1].LoadsConstant(6L))
                throw new InvalidOperationException("Unexpected regular customer count limits.");
            body.Insert(clamp - 2, CodeInstruction.Call(typeof(CustomerTraffic), "ApplyRankAdjustments"));
            return body;
        }

        private static int ApplyRankAdjustments(int count)
        {
            // Vanilla already contributes one customer for every saved rank of Prime Real Estate.
            if (Core.Active3("prime_real_estate"))
                count++;
            return Core.Active("side_street") ? count - 1 : count;
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "GetShowcaseTypeVisitorCount")]
    internal static class PrimeRealEstateShowcase
    {
        [HarmonyPostfix]
        private static void Postfix(ref int __result)
        {
            // Vanilla fills these slots with distinct, stocked categories in both the forecast and the visitor roll.
            if (Core.Active("prime_real_estate"))
                __result++;
        }
    }
}
