namespace HaniRotation;

// Recommendations use base hotbar IDs. Upgrades and replacements are matched in Jobs.Button.
internal readonly record struct Dancer(int Level, bool Aoe, uint Combo, int Esprit, int Feathers)
{
    public bool Improvising { get; init; }
    public bool Dancing { get; init; }
    public bool Technical { get; init; }
    public uint Step { get; init; }
    public bool StandardReady { get; init; }
    public bool TechnicalReady { get; init; }
    public bool Symmetry { get; init; }
    public bool Flow { get; init; }
    public bool LastDance { get; init; }
    public bool Starfall { get; init; }
    public bool Tillana { get; init; }
    public bool Dawn { get; init; }
    public bool Fan3 { get; init; }
    public bool Fan4 { get; init; }
    public bool Fan { get; init; }
    public bool Flourish { get; init; }
    public bool Devilment { get; init; }

    public Guidance Decide(bool technicalRejected = false)
    {
        if (Improvising) return default;
        if (Dancing)
            return new(Step is >= 15999 and <= 16002 ? Step : Technical ? 15998u : 15997u, 0, 0);

        bool groups = Aoe && Level >= 15;
        uint skill = Level >= 62 && Devilment ? 16011u :
            Level >= 66 && Fan3 ? 16009u :
            Level >= 86 && Fan4 ? 25791u :
            Level >= 72 && Flourish && !Symmetry && !Flow ? 16013u :
            Level >= 30 && Feathers > 0 && Fan ? (groups && Level >= 50 ? 16008u : 16007u) : 0;
        uint action = !technicalRejected && ((Level >= 82 && Tillana) || (Level >= 70 && TechnicalReady)) ? 15998u :
            Level >= 100 && Dawn && Esprit >= 50 ? 16005u :
            Level >= 90 && Starfall ? 25792u :
            Level >= 92 && LastDance ? 36983u :
            Level >= 15 && StandardReady ? 15997u :
            Level >= 76 && Esprit >= 50 ? 16005u :
            Flow && Level >= 40 ? (groups && Level >= 45 ? 15996u : 15992u) :
            Symmetry && Level >= 20 ? (groups && Level >= 35 ? 15995u : 15991u) :
            groups ? (Level >= 25 && Combo == 15993 ? 15994u : 15993u) :
            Level >= 2 && Combo == 15989 ? 15990u : 15989u;
        return new(action, skill, 0);
    }
}

internal readonly record struct Bard(int Level, bool Aoe, float Venom, float Wind, int Voice)
{
    public bool Proc { get; init; }
    public bool Blast { get; init; }
    public bool Encore { get; init; }
    public bool Resonant { get; init; }
    public bool SongEnding { get; init; }
    public bool Minuet { get; init; }
    public bool Ballad { get; init; }
    public bool Paeon { get; init; }
    public bool Pitch { get; init; }
    public bool Raging { get; init; }
    public bool BattleVoice { get; init; }
    public bool Finale { get; init; }
    public bool Barrage { get; init; }
    public bool Empyreal { get; init; }
    public bool Sidewinder { get; init; }
    public bool Bloodletter { get; init; }

    public Guidance Decide()
    {
        bool groups = Aoe && Level >= 18;
        uint action = Level >= 100 && Encore ? 36977u :
            Level >= 96 && Resonant ? 36976u :
            Level >= 86 && Blast ? 16496u :
            Level >= 80 && Voice >= 80 ? 16496u :
            groups ? (Level >= 25 && Proc ? 36974u : 106u) :
            Level >= 56 && Venom > 0 && Wind > 0 && (Venom <= 4 || Wind <= 4) ? 3560u :
            Level >= 30 && Wind <= 3 ? 113u :
            Level >= 6 && Venom <= 3 ? 100u :
            Level >= 2 && Proc ? 98u : 97u;
        uint skill = Level >= 52 && Pitch ? 7404u :
            SongEnding && Level >= 52 && Minuet ? 3559u :
            SongEnding && Level >= 30 && Ballad ? 114u :
            SongEnding && Level >= 40 && Paeon ? 116u :
            Level >= 4 && Raging ? 101u :
            Level >= 90 && Finale ? 25785u :
            Level >= 50 && BattleVoice ? 118u :
            Level >= 38 && !Proc && Barrage ? 107u :
            Level >= 54 && Empyreal ? 3558u :
            Level >= 60 && Sidewinder ? 3562u :
            Level >= 12 && Bloodletter ? (groups && Level >= 45 ? 117u : 110u) : 0;
        return new(action, skill, 0);
    }
}

internal readonly record struct Machinist(int Level, bool Aoe, uint Combo, int Heat, int Battery)
{
    public bool Overheated { get; init; }
    public float BioblasterRemaining { get; init; }
    public bool ToolCapped { get; init; }
    public bool Drill { get; init; }
    public bool Anchor { get; init; }
    public bool Saw { get; init; }
    public bool Excavator { get; init; }
    public bool FullMetal { get; init; }
    public bool Reassemble { get; init; }
    public bool Robot { get; init; }
    public bool Wildfire { get; init; }
    public bool Stabilizer { get; init; }
    public bool Hypercharge { get; init; }
    public bool FreeHeat { get; init; }
    public bool Gauss { get; init; }
    public bool Ricochet { get; init; }

    public Guidance Decide(bool sawRejected = false)
    {
        bool groups = Aoe && Level >= 18;
        uint action = Overheated && Level >= 35 && (!groups || Level >= 52) ? (groups ? 16497u : 7410u) :
            !sawRejected && Level >= 96 && Excavator ? 25788u :
            Level >= 100 && FullMetal ? 36982u :
            !sawRejected && Level >= 90 && Saw ? 25788u :
            Level >= 58 && Drill && (!groups || Level < 72 || BioblasterRemaining <= 3 || ToolCapped) ? (groups && Level >= 72 ? 16499u : 16498u) :
            Level >= 4 && Anchor && (!groups || Level >= 76) ? 2872u :
            groups ? 2870u :
            Level >= 26 && Combo == 2868 ? 2873u :
            Level >= 2 && Combo == 2866 ? 2868u : 2866u;
        bool burst = !Overheated && Level >= 30 && (Heat >= 50 || FreeHeat) &&
            action is 2866 or 2868 or 2873 or 2870;
        uint skill = Level >= 10 && Reassemble && action is 16498 or 25788 or 2872 ? 2876u :
            Level >= 40 && Battery >= 50 && Robot ? 2864u :
            burst && Level >= 45 && Wildfire ? 2878u :
            burst && Hypercharge ? 17209u :
            !Overheated && Level >= 66 && !FreeHeat && Stabilizer ? 7414u :
            groups && Level >= 50 && Ricochet ? 2890u :
            Level >= 15 && Gauss ? 2874u :
            Level >= 50 && Ricochet ? 2890u : 0;
        return new(action, skill, 0);
    }
}
