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
        // Localization assets load after OnEnable, so catalog entries store keys and
        // resolve them only when the game asks for a tooltip or description.
        internal readonly string EffectKey;
        internal readonly string ThirdKey;
        internal readonly int? Delta3;
        private readonly bool replaceSecondAtThird;
        internal StartingPerk Original;
        internal StartingPerk Upgrade;
        internal StartingPerk Preview;
        internal StartingPerk Third;
        internal StartingPerk Preview3;
        internal StartingPerk Marker;
        internal StartingPerk Marker3;

        internal Rank(string id, int delta, string effectKey,
            int? delta3 = null, string thirdKey = null, bool replaceSecondAtThird = false)
        {
            Id = id;
            SaveId = Core.Id + "." + id + "_2";
            SaveId3 = Core.Id + "." + id + "_3";
            Delta = delta;
            EffectKey = effectKey;
            Delta3 = delta3;
            ThirdKey = thirdKey;
            this.replaceSecondAtThird = replaceSecondAtThird;
        }

        internal bool HasThird { get { return Delta3.HasValue; } }
        internal int ThirdCost { get { return Original.cost + Delta + Delta3.Value; } }
        internal string Effect { get { return Loc.Get(EffectKey); } }
        internal string ThirdEffect
        {
            get
            {
                string third = Loc.Get(ThirdKey);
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
            new Rank(AlertId, 1, "effect_alert"),
            new Rank("saving", 1, "effect_saving",
                1, "effect3_saving", replaceSecondAtThird: true),
            new Rank("bad_lease", -1, "effect_bad_lease",
                -1, "effect3_bad_lease", replaceSecondAtThird: true),
            new Rank("convict", -1, "effect_convict"),
            new Rank("model_citizen", 1, "effect_model_citizen"),
            new Rank("well_connected", 2, "effect_well_connected"),
            new Rank("public_enemy", -2, "effect_public_enemy"),
            new Rank("sawyer_crew", 1, "effect_sawyer_crew"),
            new Rank("diplomatic", 2, "effect_diplomatic"),
            new Rank("intimidating", 2, "effect_intimidating"),
            new Rank("side_street", -1, "effect_side_street"),
            new Rank("nicotine_addiction", -1, "effect_nicotine_addiction",
                -1, "effect3_nicotine_addiction"),
            new Rank("narcotic_addiction", -1, "effect_narcotic_addiction",
                -1, "effect3_narcotic_addiction"),
            new Rank("alcohol_addiction", -1, "effect_alcohol_addiction",
                -1, "effect3_alcohol_addiction"),
            new Rank("secret_admirer", 1, "effect_secret_admirer",
                1, "effect3_secret_admirer"),
            new Rank("colorful_character", 1, "effect_colorful_character"),
            new Rank("blackmail", -1, "effect_blackmail"),
            new Rank("blabbermouth", -2, "effect_blabbermouth"),
            new Rank("sentinel", -2, "effect_sentinel"),
            new Rank("agoraphobia", -1, "effect_agoraphobia"),
            new Rank("welfare_program", 1, "effect_welfare_program"),
            new Rank("proficient_scavenger", 1, "effect_proficient_scavenger",
                1, "effect3_proficient_scavenger", replaceSecondAtThird: true),
            new Rank(StartingPerkList.GAMBLING_ADDICTION, -1, "effect_gambling_addiction",
                -1, "effect3_gambling_addiction", replaceSecondAtThird: true),
            new Rank("handy", 1, "effect_handy"),
            new Rank("wild_favorite", 1, "effect_wild_favorite"),
            new Rank("wild_bad_side", -1, "effect_wild_bad_side"),
            new Rank("aug_menace", 1, "effect_aug_menace"),
            new Rank("lucky", 1, "effect_lucky"),
            new Rank("unlucky", -1, "effect_unlucky"),
            new Rank("tinkerer", 1, "effect_tinkerer"),
            new Rank("careful_scavenger", 1, "effect_careful_scavenger"),
            new Rank("sycophant", 1, "effect_sycophant"),
            new Rank("awful_negotiator", -2, "effect_awful_negotiator"),
            new Rank("hoarder", 0, "effect_hoarder",
                0, "effect3_hoarder", replaceSecondAtThird: true),
            new Rank("prime_real_estate", 0, "effect_prime_real_estate",
                0, "effect3_prime_real_estate", replaceSecondAtThird: true),
            new Rank(WorkingPipesId, 2, "effect_working_pipes"),
            new Rank("vending", 2, "effect_vending"),
            new Rank("revolution_sympathizer", 1, "effect_revolution_sympathizer"),
            new Rank("known_snitch", -2, "effect_known_snitch"),
        };

        internal static readonly Dictionary<string, Rank> ByBase = new Dictionary<string, Rank>(StringComparer.Ordinal);
        internal static readonly Dictionary<string, Rank> BySave = new Dictionary<string, Rank>(StringComparer.Ordinal);
        internal static readonly Dictionary<string, Rank> BySave3 = new Dictionary<string, Rank>(StringComparer.Ordinal);
    }
}
