using System;
using System.Collections.Generic;

namespace TraitRanks
{
    internal sealed class Rank
    {
        internal readonly string Id;
        internal readonly string SaveId;
        internal readonly string SaveId3;
        internal readonly int Delta;
        internal readonly string Chinese;
        internal readonly string English;
        internal readonly int? Delta3;
        internal readonly string Chinese3;
        internal readonly string English3;
        private readonly bool replaceSecondAtThird;
        internal StartingPerk Original;
        internal StartingPerk Upgrade;
        internal StartingPerk Preview;
        internal StartingPerk Third;
        internal StartingPerk Preview3;
        internal StartingPerk Marker;
        internal StartingPerk Marker3;

        internal Rank(string id, int delta, string chinese, string english,
            int? delta3 = null, string chinese3 = null, string english3 = null, bool replaceSecondAtThird = false)
        {
            Id = id;
            SaveId = Core.Id + "." + id + "_2";
            SaveId3 = Core.Id + "." + id + "_3";
            Delta = delta;
            Chinese = chinese;
            English = english;
            Delta3 = delta3;
            Chinese3 = chinese3;
            English3 = english3;
            this.replaceSecondAtThird = replaceSecondAtThird;
        }

        internal bool HasThird { get { return Delta3.HasValue; } }
        internal int ThirdCost { get { return Original.cost + Delta + Delta3.Value; } }
        internal string Effect { get { return Core.Chinese ? Chinese : English; } }
        internal string ThirdEffect
        {
            get
            {
                string third = Core.Chinese ? Chinese3 : English3;
                return replaceSecondAtThird ? third : Effect + "\n\n" + third;
            }
        }
    }

    internal static class Catalog
    {
        internal const string AlertId = StartingPerkList.ALERT;
        internal const string WorkingPipesId = "working_pipes";
        internal static readonly string[] RetiredUpgradeIds =
        {
            Core.Id + ".maimed_2",
            Core.Id + ".banned_commissary_2",
            Core.Id + ".illiterate_2",
            Core.Id + ".short_sleeper_2",
            Core.Id + ".minimalist_2",
            Core.Id + ".ascetic_2",
            Core.Id + ".tapehead_2",
            Core.Id + ".makeshift_reactor_2",
            Core.Id + ".degenerative_osteoarthritis_2"
        };
        internal static readonly Rank[] All =
        {
            new Rank(AlertId, 1, "夜间不会遭遇盗窃。开局自带 1 台警报器，内装 1 个传输模组和 1 枚半电电池。警报器启用后，模组可提高所选派系的声望。", "Your store cannot be burglarized at night. Start with a Security Alarm fitted with one Transmitter Module and one half-charged battery. While the alarm is active, the module earns Reputation with its selected faction."),
            new Rank("saving", 1, "开局时额外获得 250 信用点。", "Begin the run with 250 extra Credits.",
                1, "开局时额外获得 350 信用点。", "Begin the run with 350 extra Credits.", replaceSecondAtThird: true),
            new Rank("bad_lease", -1, "初始房租增加 80 信用点。", "Your initial rent costs 80 extra Credits.",
                -1, "初始房租增加 120 信用点。", "Your initial rent costs 120 extra Credits.", replaceSecondAtThird: true),
            new Rank("convict", -1, "开局时安保声望减少 45 点。举报通缉名单上的顾客时，获得的奖励减少 37.5%。", "Begin with 45 less Security Reputation. Reporting wanted customers earns 37.5% less."),
            new Rank("model_citizen", 1, "开局时安保声望增加 35 点。举报通缉名单上的顾客时，获得的奖励提高 75%。", "Begin with 35 extra Security Reputation. Reporting wanted customers earns 75% more."),
            new Rank("well_connected", 2, "所有派系的初始声望均增加 20 点。", "Begin with 20 extra Reputation with every faction."),
            new Rank("public_enemy", -2, "所有派系的初始声望均减少 25 点。", "Begin with 25 less Reputation with every faction."),
            new Rank("sawyer_crew", 1, "开局即可使用地下交易所。清洁服务免费，即使店铺遭到破坏也一样。", "The Underground Exchange is available from day one. Janitorial Service is free even after vandalism."),
            new Rank("diplomatic", 2, "通过交易获得的声望提高 50%。", "Earn 50% more Reputation from trades."),
            new Rank("intimidating", 2, "实施犯罪行为时，留下的可用证据减少 50%。", "Committed crimes leave 50% less available evidence."),
            new Rank("side_street", -1, "每天少来 2 名随机顾客。", "Two fewer random customers visit each day."),
            new Rank("nicotine_addiction", -1, "如果不定期摄入尼古丁，你会受到 10% 的交易惩罚。成瘾不会自然消除。每周会有专门的烟草商人来访。", "Without regular nicotine use, you suffer a 10% trade penalty. The addiction does not clear with time. A dedicated tobacco seller visits weekly.", -1, "赛纳普斯注射器无法解除这种成瘾。仍可用心智重编程器解除。开局额外获得一包可鉴定的正品香烟。", "A Synaprest Injector cannot cure this addiction. A Mind Reprogrammer can still remove it. Start with one extra pack of genuine, inspectable cigarettes."),
            new Rank("narcotic_addiction", -1, "如果不定期使用麻醉品，你会受到 10% 的交易惩罚。成瘾不会自然消除。每周会有专门的药品商人来访。", "Without regular narcotic use, you suffer a 10% trade penalty. The addiction does not clear with time. A dedicated medicine seller visits weekly.", -1, "赛纳普斯注射器无法解除这种成瘾。仍可用心智重编程器解除。开局额外获得一支奥克西莫注射器。", "A Synaprest Injector cannot cure this addiction. A Mind Reprogrammer can still remove it. Begin with one Oxymore Injector extra."),
            new Rank("alcohol_addiction", -1, "如果不定期饮酒，你会受到 10% 的交易惩罚。成瘾不会自然消除。每周会有专门的酒商来访。", "Without regular alcohol use, you suffer a 10% trade penalty. The addiction does not clear with time. A dedicated liquor seller visits weekly.", -1, "赛纳普斯注射器无法解除这种成瘾。仍可用心智重编程器解除。开局额外获得一瓶努德卡。", "A Synaprest Injector cannot cure this addiction. A Mind Reprogrammer can still remove it. Begin with one bottle of Nudka extra."),
            new Rank("secret_admirer", 1, "开店时有机会收到神秘仰慕者送来的随机礼物。每次开店抽取时，原本的送礼概率乘以 1.5，结果最多为 100%。", "A secret admirer may leave a random gift when you open the Store. Multiply the original gift chance by 1.5 each time you roll, capped at 100%.",
                1, "连续 4 次开店都没收到礼物时，下次开店必定收到一份。", "If you receive no gift on four consecutive Store openings, you are guaranteed a gift on the next opening."),
            new Rank("colorful_character", 1, "开局时额外获得 5 个特性栏位。", "Choose up to five additional traits when starting a run."),
            new Rank("blackmail", -1, "勒索者每周向你索要封口费，金额提高 50%。拒付后，你的秘密会被曝光，多数派系的声望会一次性大幅下降。", "Your blackmailer demands a weekly payment that costs 50% more. If your secret is exposed, you take a major one-time Reputation loss with most factions."),
            new Rank("blabbermouth", -2, "实施犯罪行为时，留下的可用证据增加 50%。获得的黑市和革命军声望减少 67%。", "Crimes leave 50% more usable evidence. Positive Reputation gains with the Black Market and the Revolution are reduced by 67%."),
            new Rank("sentinel", -2, "你患有无法治愈的自身免疫疾病，必须每周注射免疫宁。开局有 2 支正品免疫宁注射器，已累积 19 点损伤。损伤达到 20 点时，你会死亡。", "You have an incurable autoimmune disorder and need a weekly Immunivax injection. Begin with two genuine Immunivax Injectors and 19 points of accumulated damage. At 20 damage, you die."),
            new Rank("agoraphobia", -1, "夜间外出后，你必须在店里休息 3 晚才能再次外出。", "After an after-hours outing, spend three nights resting at the Store before you can go out again."),
            new Rank("welfare_program", 1, "你每周有资格领取福利券，面额比常规发放高 50%。核算资产超过 3,000 信用点时，仍会发一张面额 40 的券。", "Receive a weekly welfare stamp worth 50% more than the usual amount. When assessed wealth exceeds 3,000 Credits, you still receive one 40-Credit stamp."),
            new Rank("proficient_scavenger", 1, "每次前往垃圾倾倒场时，你可以额外搜寻 3 次。", "Get three extra searches each time you visit the Dumping Grounds.",
                1, "每次前往垃圾倾倒场时，你可以额外搜寻 4 次。", "Get four extra searches each time you visit the Dumping Grounds.", replaceSecondAtThird: true),
            new Rank(StartingPerkList.GAMBLING_ADDICTION, -1, "开局即解锁彩票相关内容。有机会时，你会不由自主地购买彩票。彩票商人每周一、周四到访。成瘾可以治愈。", "Lottery content is available from day one. You buy Lottery Tickets compulsively when you get the chance. The lottery representative visits on Mondays and Thursdays. The addiction can be cured.",
                -1, "开局即解锁彩票相关内容，并获得 2 张彩票。有机会时，你会不由自主地购买彩票。彩票商人每周一、周四、周六到访。赛纳普斯注射器无法解除这种成瘾。仍可用心智重编程器解除。", "Lottery content is available from day one, and you start with two Lottery Tickets. You buy Lottery Tickets compulsively when you get the chance. The lottery representative visits on Mondays, Thursdays, and Saturdays. A Synaprest Injector cannot cure this addiction. A Mind Reprogrammer can still remove it.", replaceSecondAtThird: true),
            new Rank("handy", 1, "开局自带一个已解锁 6 格的破旧工具箱，内有破旧的螺丝刀、剪线钳、撬棍和等离子切割机各 1 件，以及 1 个手电筒和 1 个拾荒扫描仪。", "Begin with a shabby toolbox with six unlocked slots. It contains a shabby screwdriver, wire cutter, crowbar, and plasma cutter, plus a Flashlight and a Scav Scanner."),
            new Rank("wild_favorite", 1, "王尔德的人脉升级费用降低 15%，保险费降低 70%。", "Pay 15% less for Wild's network upgrades and 70% less for insurance."),
            new Rank("wild_bad_side", -1, "王尔德的人脉升级费用提高 15%，保险费提高 75%。", "Pay 15% more for Wild's network upgrades and 75% more for insurance."),
            new Rank("aug_menace", 1, "开局即解锁改造体相关内容。击杀改造体的奖励提高 37.5%，后续访客每隔 3–5 天安排一次。危机不会自行结束，放走太多改造体会导致游戏结束。", "Augmented encounters are unlocked from day one. Earn 37.5% more for taking down an aug. Later encounters are scheduled 3–5 days apart. The menace persists, and too many escapes end the run."),
            new Rank("lucky", 1, "开局时幸运增加 25 点。", "Begin the run with 25 extra Luck."),
            new Rank("unlucky", -1, "开局时幸运减少 25 点。", "Begin the run with 25 less Luck."),
            new Rank("tinkerer", 1, "升级物品时，有 30% 的概率保留所用材料。", "When upgrading an item, you have a 30% chance to keep the material you used."),
            new Rank("careful_scavenger", 1, "每次前往垃圾倾倒场时，你会少 1 次搜寻机会，但搜寻时不会受伤。", "You get one fewer search per visit to the Dumping Grounds and cannot be injured while searching."),
            new Rank("sycophant", 1, "开局时上层声望增加 20 点。获得的上层声望提高 35%，上层顾客的预算提高 15%。", "Begin with 20 extra Upper Levels Reputation. Positive Reputation gains with the Upper Levels increase by 35%, and their customers have 15% more to spend."),
            new Rank("awful_negotiator", -2, "你无法与顾客议价，并且始终受到 8% 的交易惩罚。", "You cannot haggle with customers and have a permanent 8% trade penalty."),
            new Rank("hoarder", 0, "开局时物品栏底部堆着三堆杂物。开局的休息堆和服务堆各需推进 15 次才能清空。开局的工具堆需要分别使用撬棍、剪线钳、等离子切割机和螺丝刀。", "Three piles of debris occupy the bottom of your inventory at the start. The starting rest and service piles each take 15 steps to clear. The starting tool pile needs a crowbar, wire cutter, plasma cutter, and screwdriver.",
                0, "开局时物品栏底部堆着三堆杂物。开局的休息堆和服务堆各需推进 20 次才能清空。开局的工具堆需要分别使用撬棍、剪线钳、等离子切割机、螺丝刀和手电筒。", "Three piles of debris occupy the bottom of your inventory at the start. The starting rest and service piles each take 20 steps to clear. The starting tool pile needs a crowbar, wire cutter, plasma cutter, screwdriver, and flashlight.", replaceSecondAtThird: true),
            new Rank("prime_real_estate", 0, "每天多 1 个普通顾客名额，普通顾客总数最多 6 名。橱窗可多通过 1 个不同的商品类别吸引买家。初始房租增加 175 信用点。", "Add one daily regular customer slot, up to a total of six. The display can attract a buyer for one additional product category. Initial rent costs 175 extra Credits.",
                0, "每天多 2 个普通顾客名额，普通顾客总数最多 6 名。橱窗可多通过 1 个不同的商品类别吸引买家。初始房租增加 300 信用点。", "Add two daily regular customer slots, up to a total of six. The display can attract a buyer for one additional product category. Initial rent costs 300 extra Credits.", replaceSecondAtThird: true),
            new Rank(WorkingPipesId, 2, "开局时水管已接通，可从水龙头取用不限量的锈水。另获得 1 盏紫外线灯和 1 台水质扫描仪。", "Your water lines are connected from day one, with an unlimited supply of Rustwater. Begin with one UV Lamp and one AquaScan."),
            new Rank("vending", 2, "开局时，店门口已装好一台自动贩卖机，能在夜间自动卖货。容量和吸引力均已升满，附带 1 枚满电电池。", "Begin with an overnight Vending Machine installed outside the Store. Its capacity and attractiveness are fully upgraded, and it comes with a fully charged energy cell."),
            new Rank("revolution_sympathizer", 1, "开局时革命军声望增加 30 点。第 8 天过后，满足市场委托条件时，每周四额外从革命军的原版委托中抽取一条。已有同一委托时不会重复发布。", "Begin with 30 extra Revolution Reputation. After day 8, once you qualify for Marketplace Requests, one extra request is drawn from the Revolution's regular pool each Thursday. An active request will not be posted twice."),
            new Rank("known_snitch", -2, "通缉名单上的顾客不会光顾你的店铺。开局时，革命军和黑市的声望各减少 20 点。", "Wanted customers stay away from your Store. Begin with 20 less Reputation with both the Revolution and the Black Market.")
        };

        internal static readonly Dictionary<string, Rank> ByBase = new Dictionary<string, Rank>(StringComparer.Ordinal);
        internal static readonly Dictionary<string, Rank> BySave = new Dictionary<string, Rank>(StringComparer.Ordinal);
        internal static readonly Dictionary<string, Rank> BySave3 = new Dictionary<string, Rank>(StringComparer.Ordinal);
    }
}
