using System;
using System.Collections.Generic;

namespace TraitRanks
{
    internal sealed class Rank
    {
        internal readonly string Id;
        internal readonly int Delta;
        internal readonly string Chinese;
        internal readonly string English;
        internal readonly int? Delta3;
        internal readonly string Chinese3;
        internal readonly string English3;
        internal StartingPerk Original;
        internal StartingPerk Upgrade;
        internal StartingPerk Preview;
        internal StartingPerk Third;
        internal StartingPerk Preview3;
        internal StartingPerk Marker;
        internal StartingPerk Marker3;

        internal Rank(string id, int delta, string chinese, string english,
            int? delta3 = null, string chinese3 = null, string english3 = null)
        {
            Id = id;
            Delta = delta;
            Chinese = chinese;
            English = english;
            Delta3 = delta3;
            Chinese3 = chinese3;
            English3 = english3;
        }

        internal string SaveId { get { return Core.Id + "." + Id + "_2"; } }
        internal string SaveId3 { get { return Core.Id + "." + Id + "_3"; } }
        internal bool HasThird { get { return Delta3.HasValue; } }
        internal string Effect { get { return Core.Chinese ? Chinese : English; } }
        internal string Effect3 { get { return Core.Chinese ? Chinese3 : English3; } }
    }

    internal static class Catalog
    {
        internal const string AlertId = StartingPerkList.ALERT;
        internal const string RetiredAlertUpgradeId = Core.Id + "." + AlertId + "_2";
        internal const string WorkingPipesId = "working_pipes";
        internal const string RetiredWorkingPipesUpgradeId = Core.Id + "." + WorkingPipesId + "_2";
        internal static readonly string[] RetiredUpgradeIds =
        {
            RetiredAlertUpgradeId,
            RetiredWorkingPipesUpgradeId,
            Core.Id + ".maimed_2",
            Core.Id + ".banned_commissary_2",
            Core.Id + ".illiterate_2"
        };
        internal static readonly Rank[] All =
        {
            new Rank("saving", 1, "开局额外资金从 150 提升至 300。", "Starting bonus rises from 150 to 300 credits."),
            new Rank("bad_lease", -1, "初始房租加价从 40 提升至 80。", "Starting rent surcharge rises from 40 to 80."),
            new Rank("convict", -1, "安保初始声望 -45，举报奖励降至 62.5%。", "Starting Security reputation is −45. Report rewards fall to 62.5%."),
            new Rank("model_citizen", 1, "安保初始声望 +35，举报奖励升至 200%。", "Starting Security reputation is +35. Report rewards rise to 200%."),
            new Rank("well_connected", 2, "所有阵营初始声望加成从 +15 提至 +20。", "Starting reputation bonus rises from +15 to +20 with every faction."),
            new Rank("public_enemy", -2, "所有阵营初始声望惩罚从 -15 增至 -25。", "Starting reputation penalty rises from −15 to −25 with every faction."),
            new Rank("sawyer_crew", 1, "索耶的清洁服务在店铺被破坏后仍免费。", "Sawyer's janitorial service stays free after vandalism."),
            new Rank("diplomatic", 2, "交易声望加成从约 33% 提至 50%。", "The trade reputation bonus rises from about 33% to 50%."),
            new Rank("intimidating", 2, "犯罪安保压力的降低幅度从约 33% 提至 50%。", "The reduction in Security pressure from crimes rises to 50%."),
            new Rank("side_street", -1, "普通额外客流惩罚从 -1 增至 -2。", "The penalty to extra regular customers rises from −1 to −2."),
            new Rank("nicotine_addiction", -1, "成瘾不会自然痊愈；戒断期交易惩罚 10%（原版 8%）。", "The addiction never clears on its own. Withdrawal trade penalty is 10% instead of 8%.", -1, "成瘾同样无法被黑色注射器治愈。", "The addiction also cannot be cured by a black injector."),
            new Rank("narcotic_addiction", -1, "成瘾不会自然痊愈；戒断期交易惩罚 10%（原版 8%）。", "The addiction never clears on its own. Withdrawal trade penalty is 10% instead of 8%.", -1, "成瘾同样无法被黑色注射器治愈。", "The addiction also cannot be cured by a black injector."),
            new Rank("alcohol_addiction", -1, "成瘾不会自然痊愈；戒断期交易惩罚 10%（原版 8%）。", "The addiction never clears on its own. Withdrawal trade penalty is 10% instead of 8%.", -1, "成瘾同样无法被黑色注射器治愈。", "The addiction also cannot be cured by a black injector."),
            new Rank("secret_admirer", 1, "每日收到礼物的概率提高约 50%，上限 100%。", "Daily gift chance rises by about 50%, up to 100%."),
            new Rank("colorful_character", 2, "额外天赋栏位从 3 个增至 5 个。", "Extra trait slots increase from 3 to 5."),
            new Rank("blackmail", -1, "每次勒索金额提高 50%。", "Each blackmail demand costs 50% more."),
            new Rank("blabbermouth", -2, "黑市与革命声望正收益只剩 33%，犯罪安保压力提高 50%。", "Keep only 33% of positive Black Market and Revolution reputation gains. Crime adds 50% more Security pressure."),
            new Rank("minimalist", -1, "主物品栏宽度从 20 格缩至 18 格。", "Main inventory width drops from 20 to 18."),
            new Rank("ascetic", -1, "主物品栏宽度从 16 格缩至 14 格。", "Main inventory width drops from 16 to 14."),
            new Rank("sentinel", -2, "开局哨兵损伤池为 19，距离 20 的死亡线只差 1 点。", "Start with a Sentinel pool of 19, one point away from the lethal threshold of 20."),
            new Rank("agoraphobia", -1, "夜间外出后休息 3 晚（原为 2 晚）。", "Rest for three nights after an outing, up from two."),
            new Rank("welfare_program", 1, "福利券面额提高 50%；资产超过 3,000 时每周仍发一张面额 40 的券。", "Each welfare stamp is worth 50% more. Above 3,000 total wealth you still receive one 40-value stamp every week."),
            new Rank("proficient_scavenger", 1, "额外搜寻次数从 +2 提至 +3。", "Bonus scavenging attempts rise from +2 to +3."),
            new Rank("gambling_addiction", -1, "彩票商人每周第 2 天与第 5 天各来一次（原版仅第 5 天）。", "The lottery representative visits on days 2 and 5 of every week instead of day 5 only."),
            new Rank("tapehead", 1, "已有开局磁带之外，额外获得两盒可收集的旧磁带。", "Start with two collectible degraded tapes in addition to the original set."),
            new Rank("handy", 1, "开局工具箱已有工具外，额外获得 1 个备用螺丝刀和 1 个备用撬棍。", "Start with a spare screwdriver and crowbar alongside the original toolbox."),
            new Rank("wild_favorite", 1, "人脉升级享 8.5 折，保险享 3 折。", "Network upgrades cost 85% and insurance costs 30% of their normal prices."),
            new Rank("wild_bad_side", -1, "人脉升级涨价 15%，保险涨价 75%。", "Network upgrades cost 15% more and insurance costs 75% more."),
            new Rank("aug_menace", 1, "义体威胁的原版奖励加成从 25% 提至 37.5%。", "The original Aug Menace reward bonus rises from 25% to 37.5%."),
            new Rank("lucky", 1, "初始幸运加成从 +15 提至 +25。", "Starting luck bonus rises from +15 to +25."),
            new Rank("unlucky", -1, "初始幸运惩罚从 -15 增至 -25。", "Starting luck penalty rises from −15 to −25."),
            new Rank("tinkerer", 1, "升级保留材料的概率从 20% 提至 30%。", "Chance to retain upgrade material rises from 20% to 30%."),
            new Rank("careful_scavenger", 1, "依然免受搜寻伤害，搜寻次数只减少 1 次。", "Keep scavenging wound immunity and lose only one attempt."),
            new Rank("sycophant", 1, "上层初始声望 +20、正声望收益 +35%、顾客预算 +15%。", "Upper Levels start at +20 reputation, with +35% positive reputation gains and +15% client budgets."),
            new Rank("awful_negotiator", -2, "原版交易价格惩罚从 5% 增至 8%。", "The original trade price penalty rises from 5% to 8%."),
            new Rank("hoarder", 0, "开局垃圾堆保留；休息堆与服务堆各需 15 次清运，工具堆需撬棍、剪线钳、焊枪、螺丝刀和手电筒各用一次。", "Keep the starting debris piles. The rest and service piles each need 15 nights; the tool pile needs a crowbar, wire cutter, welder, screwdriver and flashlight."),
            new Rank("makeshift_reactor", 1, "反应堆每晚发电量提高 50%（向下取整）。", "Reactor overnight generation rises by 50%, rounded down."),
            new Rank("short_sleeper", 2, "夜间外出后，次日额外增加 1 名普通顾客。", "After an outing, gain one extra regular customer the next day."),
            new Rank("prime_real_estate", 0, "普通额外客流变为 +2，初始房租加价变为 200。", "Gain two extra regular customers. Starting rent surcharge rises to 200."),
            new Rank("vending", 1, "开局售货机的初始补货额度从 50 提升至 75。", "Starting vending machine restock credit rises from 50 to 75."),
            new Rank("revolution_sympathizer", 1, "革命阵营初始声望加成从 +25 提至 +30；每周第 5 天固定额外生成一条革命委托（可与 80% 概率那条叠加）。", "Starting Revolution reputation bonus rises from +25 to +30. One extra Revolution request is guaranteed on day 5 of every week, on top of the 80% roll."),
            new Rank("degenerative_osteoarthritis", -1, "拾荒次数每 5 天下降一次（原为 7 天）。", "Scavenging attempts decline every five days instead of seven."),
            new Rank("known_snitch", -2, "革命与黑市初始声望惩罚从 -10 增至 -20。", "Starting Revolution and Black Market reputation penalties rise from −10 to −20.")
        };

        internal static readonly Dictionary<string, Rank> ByBase = new Dictionary<string, Rank>(StringComparer.Ordinal);
        internal static readonly Dictionary<string, Rank> BySave = new Dictionary<string, Rank>(StringComparer.Ordinal);
        internal static readonly Dictionary<string, Rank> BySave3 = new Dictionary<string, Rank>(StringComparer.Ordinal);
    }
}
