#nullable enable
using System;
using System.Collections.Generic;

namespace HaniRotation;

// Each family starts with the hotbar command. Only accept its known hostile
// replacements. The client owns combo progression, procs and cooldowns.
internal sealed record PvpKit(uint[] Basic, bool Combo, uint[][] Priority, uint[][] Abilities, uint Barrier = 0)
{
    private static readonly Dictionary<JobId,PvpKit> Kits = new()
    {
        // Paladin through Gunbreaker
        [JobId.Paladin] = new([29058,29059,29060,29061,41428,41429,29071,29072,29073],true,
            [[41430],[29062,42194]],[[41431,42194]],29067),
        [JobId.Warrior] = new([29074,29075,29076,29077,29078,41432],true,[],[],29082),
        [JobId.DarkKnight] = new([29085,29086,29087,29088,41434,41435,41436,41437],true,[],[],29093),
        [JobId.Gunbreaker] = new([29098,29099,29100,29101],true,[[29102,29103,29104]],
            [[29106,29107,29108,29109,29110],[29128]],41443),

        [JobId.Monk] = new([29475,29476,29477,41444,41445,41446,29478],true,[[41448],[41509]],[]),
        [JobId.Dragoon] = new([29486,29487,29488,41449,29489,29495,41450],true,[[29490]],[[29491,29492]]),
        [JobId.Ninja] = new([29500,29501,29502,29503,41452],true,[[29505,29506]],[[41451]]),
        [JobId.Samurai] = new([29523,29524,29525,41454,41455],true,[[29530,29531]],[[29535]]),
        [JobId.Reaper] = new([29538,29539,29540,29543,29544,29554,41456,41458],true,
            [[29546],[29545]],[[29547,29548],[29549]]),
        [JobId.Viper] = new([39157,39159,39161,39158,39160,39163,39169,39170,39171,39172,39173],true,
            [[39166,39167],[39168]],[[39183,39174,39175,39176,39177,39178,39179,39180,39181,39182]]),

        [JobId.Bard] = new([29391,29392],false,[[29393,29394],[41464,41465,41466,41964]],[[29395]]),
        [JobId.Machinist] = new([29402,29403,41468],false,[[41469],[29405,29406,29407,29408]],[[29409]]),
        [JobId.Dancer] = new([29416,29417,29418,29419,29420,41472],true,[[29421]],[[29428]]),
        [JobId.BlackMage] = new([29649,29650,29651,30896,41473,41480],false,
            [[29663],[29658]],[]),
        [JobId.Summoner] = new([29664,29665,29666,41482],false,[[29669],[29671]],[[41483,41484,41485]]),
        [JobId.Pictomancer] = new([39191,39192,39193,39194,39195,39196],false,
            [[39782,39783],[39198,39199]],[[39209,39205,39206,39207,39208]]),

        [JobId.WhiteMage] = new([29223,41499],false,[[29226]],[[29228]]),
        [JobId.Scholar] = new([29231,41500],false,[[29233]],[[29716]]),
        [JobId.Astrologian] = new([29242,29246],false,[[29244,29248]],[]),
        [JobId.Sage] = new([29256,29257],false,[[29259,41658],[29260]],[[29262,29263]])
    };

    internal static readonly uint[] Ice = [29653,29654,29655,30897,41474,41481];
    internal static PvpKit? For(JobId job) => Kits.GetValueOrDefault(job);

    internal uint[]? Family(uint command)
    {
        if (Basic[0] == command) return Basic;
        if (Basic[0] == 29649 && command == Ice[0]) return Ice;
        foreach (var family in Priority) if (family[0] == command) return family;
        foreach (var family in Abilities) if (family[0] == command) return family;
        return null;
    }

    internal uint Display(uint command, uint adjusted, uint apparent, bool combo)
    {
        if (combo) return Combo && Basic.AsSpan().Contains(apparent) ? apparent : 0;
        if ((Barrier != 0 && command == Barrier) || command is RedMagePvp.Guard or RedMagePvp.Purify or RedMagePvp.Recuperate)
            return adjusted == command ? command : 0;
        return Family(command) is { } family && family.AsSpan().Contains(adjusted) ? adjusted : 0;
    }

    internal bool UseBarrier(RedMagePvp state) => Barrier != 0 && state.Combat && !state.Controlled &&
        !state.Protected && state.Hp > 0 && state.Hp * 100L <= state.MaxHp * 75L;

    internal static Guidance Select(ActionCheck main, ActionCheck extra, ActionCheck distant) =>
        new(main.Adjusted,extra.Adjusted,main.Adjusted == 0 ? distant.Adjusted : 0);

    internal static bool NeedsStillness(uint id) => id is 29223 or 29231 or 29242 or 29256
        or 29260 or 29530 or 29554 or 29649 or 29650 or 29651 or 30896 or 41473 or 41480
        or 29664 or 29665 or 29669 or 39194 or 39195 or 39196 or 41454;

    internal static bool AttackAllowed(bool enemy, bool guarded, bool controlled, bool casting,
        bool sameTarget, float remaining) => enemy && !guarded && !controlled &&
        (!casting || (sameTarget && remaining is >= 0 and <= 0.75f));
}
