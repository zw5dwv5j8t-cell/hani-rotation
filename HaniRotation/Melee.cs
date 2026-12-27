namespace HaniRotation;

// Base button IDs keep guidance stable through upgrades and temporary replacements.
internal readonly record struct Melee(int Level, bool Aoe, uint Combo)
{
    public Guidance Monk(bool raptor, bool coeurl, int opoFury, int raptorFury, int coeurlFury,
        bool blitz, uint ability, bool wind = false, bool fire = false)
    {
        uint action = Level >= 60 && blitz ? 25764u :
            Level >= 100 && fire ? 36950u : Level >= 96 && wind ? 36949u :
            coeurl && Level >= 6 ? (Aoe && Level >= 30 ? 70u : Level >= 30 && coeurlFury == 0 ? 66u : 56u) :
            raptor && Level >= 4 ? (Aoe && Level >= 45 ? 16473u : Level >= 18 && raptorFury == 0 ? 61u : 54u) :
            Aoe && Level >= 26 ? 62u : Level >= 50 && opoFury == 0 ? 74u : 53u;
        return new(action, ability, 0);
    }

    public uint DiveFollowUp(bool flight, bool starcross) =>
        Level >= 92 && flight ? 36953u : Level >= 100 && starcross ? 36956u : 0;

    public const uint PowerSurge = 2720;

    public Guidance Dragoon(float power, float dot, uint ability)
    {
        uint action = Aoe && Level >= 40 ? Combo switch
        {
            86 when Level >= 62 => 7397u, 7397 when Level >= 72 => 16477u, _ => 86u
        } : Combo switch
        {
            75 when Level >= 18 && (power <= 10 || Level >= 50 && dot <= 8) => 87u,
            75 when Level >= 4 => 78u,
            78 when Level >= 26 => 84u, 87 when Level >= 50 => 88u,
            84 when Level >= 56 => 3554u, 88 when Level >= 58 => 3556u,
            3554 or 3556 when Level >= 64 => 36952u, _ => 75u
        };
        return new(action, ability, 0);
    }

    public bool CanBunshin(int ninki, bool phantom) => Level >= 80 && ninki >= 50 && !phantom;

    public Guidance Ninja(int kazematoi, bool signs, bool raiju, bool phantom, uint ability)
    {
        if (signs) return default;
        uint action = Level >= 82 && phantom ? 25774u :
            Level >= 90 && raiju && !Aoe ? 25778u :
            Aoe && Level >= 38 ? (Level >= 52 && Combo == 2254 ? 16488u : 2254u) :
            Combo == 2242 && Level >= 26 ? (Level >= 54 && kazematoi == 0 ? 3563u : 2255u) :
            Combo == 2240 && Level >= 4 ? 2242u : 2240u;
        return new(action, ability, 0);
    }

    public uint SamuraiBurst(int kenki, bool zanshin, bool ogi) =>
        Level >= 96 && zanshin && kenki >= 50 ? 36964u :
        Level >= 68 && !zanshin && !ogi && kenki <= 50 ? 16482u : 0;

    public Guidance Samurai(bool getsu, bool ka, bool setsu, bool meikyo, float dot,
        bool repeat, uint ability, bool ogi = false, bool kaeshi = false)
    {
        int sen = (getsu ? 1 : 0) + (ka ? 1 : 0) + (setsu ? 1 : 0);
        bool groups = Aoe && Level >= 26;
        bool spend = sen == 3 || sen == 2 && (groups || Level < 50) ||
            sen == 1 && !groups && dot <= 5;
        // Kasha unlocks before Oka. Build the second Sen via Shifu at 40–44.
        bool useAreaCombo = groups && !(Level is >= 40 and < 45 && getsu);
        uint action = Level >= 90 && kaeshi ? 25781u :
            Level >= 74 && repeat ? 16483u :
            Level >= 90 && ogi ? 25781u :
            Level >= 30 && spend ? 7867u :
            Level >= 50 && meikyo ? (groups ? (!getsu ? 7484u : 7485u) : !getsu ? 7481u : !ka ? 7482u : 7480u) :
            useAreaCombo ? (Combo != 7483 || Level < 35 ? 7483u : getsu && Level >= 45 ? 7485u : 7484u) :
            Combo == 7478 && Level >= 30 ? 7481u :
            Combo == 7479 && Level >= 40 ? 7482u :
            Combo != 7477 || Level < 4 ? 7477u :
            Level >= 50 && getsu && ka ? 7480u :
            Level >= 18 && (Level >= 40 ? getsu : FastBuffMissing) ? 7479u : 7478u;
        return new(action, ability, 0);
    }

    public bool FastBuffMissing { get; init; }

    public static bool CanEnshroud(int shroud, bool idealHost) => shroud >= 50 || idealHost;

    public Guidance Reaper(float design, bool reaver, bool gallows, int lemure, bool cross,
        bool charge, bool perfectio, uint ability, bool harvest = false)
    {
        bool groups = Aoe && Level >= 25;
        uint action = Level >= 100 && perfectio ? 24398u :
            Level >= 80 && lemure > 0 ? (Level >= 90 && lemure == 1 ? 24398u :
                groups ? 24384u : cross ? 24383u : 24382u) :
            Level >= 70 && reaver ? (groups ? 24384u : gallows ? 24383u : 24382u) :
            Level >= 88 && harvest ? 24385u :
            Level >= 10 && design <= 5 ? (groups && Level >= 35 ? 24379u : 24378u) :
            Level >= 60 && charge ? (groups && Level >= 65 ? 24381u : 24380u) :
            groups ? (Level >= 45 && Combo == 24376 ? 24377u : 24376u) :
            Level >= 30 && Combo == 24374 ? 24375u : Level >= 5 && Combo == 24373 ? 24374u : 24373u;
        return new(action, ability, 0);
    }

    // A blocked spender or charge can fall back to the current combo step.
    // Never suggest breaking a Generation or Coil/Den sequence.
    public uint ViperFallback(uint first, bool reaving, bool swift, bool bane, int tribute, int vice) =>
        tribute != 0 || vice != 0 ? 0 : Viper(first, reaving, swift, bane, 0, false, false, 0).Primary;

    public Guidance Viper(uint first, bool reaving, bool swift, bool bane, int tribute,
        bool awaken, bool fury, uint ability, int vice = 0, bool charged = false)
    {
        bool groups = Aoe && Level >= 25;
        uint action = Level >= 90 && tribute > 0 ? (tribute - (Level >= 96 ? 1 : 0)) switch
        {
            4 => 34627u, 3 => 34628u, 2 => 34629u, 1 => 34630u, _ => 34626u
        } : Level >= 65 && vice is 1 or 3 ? 34621u :
            Level >= 65 && vice == 2 ? 34622u :
            Level >= 70 && vice is 4 or 6 ? 34624u :
            Level >= 70 && vice == 5 ? 34625u :
            Level >= 90 && awaken ? 34626u :
            Level >= 82 && fury ? 34633u :
            charged && Level >= 65 ? (groups && Level >= 70 ? 34623u : 34620u) :
            first == 34608 ? (Level >= 20 && swift ? 34607u : 34606u) :
            first is 34610 or 34612 ? (bane ? 34607u : 34606u) :
            first == 34616 ? (Level >= 45 && swift ? 34615u : 34614u) :
            first == 34618 ? (bane ? 34615u : 34614u) :
            groups ? (Level >= 35 && reaving ? 34615u : 34614u) :
            Level >= 10 && reaving ? 34607u : 34606u;
        return new(action, ability, 0);
    }
}
