namespace HaniRotation;

internal enum Availability { Blocked, Ready, Distant }

internal readonly record struct Guidance(uint Primary, uint Secondary, uint Approach)
{
    // Player status IDs, not ActionManager errors. A 579 alone is still reportable.
    internal static string Incapacitation(uint status, bool harmful = false, bool locksActions = false) => status switch
    {
        1 => "Petrification",
        3 => "Sleep",
        4 => "Daze",
        11 or 1047 or 1283 => "Confused",
        // These forms restrict normal job actions without setting LockActions.
        // Match player statuses only (565 here is unrelated to the range result).
        511 => "Fire Toad",
        371 or 2305 => "Zombification",
        439 or 441 or 2671 => "Toad",
        565 or 2727 => "Transfiguration",
        613 or 1134 or 1356 => "Imp",
        644 => "Chicken",
        998 => "Bigbulge Goblixer",
        999 => "Swiftkicks Goblixer",
        1292 => "Piggy",
        1546 => "Odder",
        3085 => "Miracle of Nature",
        3502 => "Owlet",
        4583 => "Beyond Beleafed",
        4586 => "Away with the Fae",
        5317 => "Occult Toad",
        783 => "Down for the Count",
        930 or 1055 => "Fetters",
        2 or 3408 => "Stun",
        991 => "Seduced",
        5174 => "Forced March",
        _ when harmful && locksActions => "Actions disabled",
        _ => ""
    };

    // Silence 1347 locks all actions in the game sheet. These variants only block spells.
    internal static bool SpellSilence(uint status) => status is 7 or 1060 or 4470;

    // 581 is generic. Require the actual debuff and the adjusted action's spell category.
    internal static bool SilenceBlock(bool silenced, uint status, uint category) =>
        silenced && status == 581 && category == 2;

    // Retry only independently timed tools. Preserve approach cues and special sequences.
    public bool RetryWithoutTool(Availability main) =>
        main == Availability.Blocked && NextGlobal.TimedTool(Primary);

    public static bool CheckRecast(bool ability, int group) => ability || group != 57;

    internal const long OutOfRange = 565, NoLineOfSight = 562;
    internal static float EffectiveReach(float reach) => reach < 0 ? 3 : reach;

    public static Availability Check(uint id, uint status, float distance, float reach, long? rangeResult)
    {
        // The native range result can disagree with our hitbox estimate.
        // Never turn a separate action restriction or obstructed sightline into a usable cue.
        if (status != 0 || rangeResult == NoLineOfSight) return Availability.Blocked;
        if (rangeResult == OutOfRange) return Availability.Distant;
        if (rangeResult is not null and not 0)
            return rangeResult == 566 && distance > EffectiveReach(reach) ? Availability.Distant : Availability.Blocked;
        int radius = Jobs.Radius(id);
        return radius > 0 && distance > radius ? Availability.Distant : Availability.Ready;
    }

    public Guidance Filter(Availability main, Availability ability, Availability approach) =>
        new(main == Availability.Ready ? Primary : 0,
            ability == Availability.Ready ? Secondary : 0,
            main == Availability.Distant ? Primary : approach == Availability.Distant ? Approach : 0);
}

internal readonly record struct Rotation(int Level, int Black, int White, bool Instant,
    bool Fire, bool Stone, bool InRange, bool Swordplay, uint Combo, uint Jolt,
    uint Thunder, uint Aero, bool Fleche, bool Contre)
{
    public bool Aoe { get; init; }
    public bool MoulinetRange { get; init; }
    private bool Groups => Aoe && Level >= 15;
    public bool Pull { get; init; }
    public bool Combat { get; init; }
    public bool Weave { get; init; }
    public bool Buffed { get; init; }
    public bool Accelerated { get; init; }
    public bool Swift { get; init; }
    public bool Engagement { get; init; }
    public int Charges { get; init; }
    public float EmboldenIn { get; init; }
    public float ManaficationIn { get; init; }
    public float Vice { get; init; }
    public float Prefulgence { get; init; }
    public float FireTime { get; init; }
    public float StoneTime { get; init; }
    public float GrandTime { get; init; }

    // A visible Jolt can start a pull when the preferred long cast has no usable slot.
    internal static bool OpeningSpell(uint action) => action is 7503 or 7524 or 37004 or 7505 or 7507 or 25855 or 25856
        or 16524 or 16525 or 7509 or 16526 or 7510 or 7511;

    internal static bool JoltFallback(uint primary, ActionCheck jolt, Cue drawn) =>
        primary is 7505 or 7507 or 16524 or 16525 &&
        jolt is { Button: 7503, Adjusted: 7503 or 7524 or 37004, Result: Availability.Ready or Availability.Distant } &&
        (drawn & (Cue.Primary | Cue.Approach)) == 0;

    // Predict only deterministic effects. A cancelled cast drops the prediction next frame.
    public Rotation Preview(uint cast) => Button(cast) switch
    {
        16524 => this with { Black = Black + 7, Instant = true },
        16525 => this with { White = White + 7, Instant = true },
        7509 => this with { Black = Black + 3, White = White + 3, Instant = true },
        7503 => this with { Black = Black + 2, White = White + 2, Instant = true },
        7505 => this with { Black = Black + 6, Instant = true },
        7507 => this with { White = White + 6, Instant = true },
        7510 => this with { Black = Black + 5, Fire = false, Instant = true },
        7511 => this with { White = White + 5, Stone = false, Instant = true },
        _ => this
    };

    // Match the permanent hotbar button even when the game transforms its action.
    public static uint Button(uint id) => id switch
    {
        16526 => 7509,
        7530 or 37002 or 37003 => 7513,
        7524 or 37004 or 16530 or 25858 or 37006 => 7503,
        25855 or 7525 => 7505,
        25856 or 7526 => 7507,
        7527 or 45960 => 7504, 7528 or 45961 => 7512, 7529 or 45962 => 7516,
        37005 => 7520, 37007 => 7521,
        _ => id
    };

    public uint NextStrike => Button(Combo) switch
    {
        7504 when Level >= 35 => 7512,
        7512 when Level >= 50 => 7516,
        _ => 7504
    };

    private uint Ability(bool chain, bool ready)
    {
        bool burst = Level >= 58 && EmboldenIn <= 0 && !Buffed;
        bool free = Level >= 60 && ManaficationIn <= 0 && !Swordplay && !chain && (!Groups || MoulinetRange);
        if (!Combat || !Weave) return 0;
        // After the opening pair, weave Swiftcast and Fleche before the burst pair.
        // Gauge changes, skipped abilities or a different start naturally exit this priority.
        if (!Groups && Level >= 60 && burst && !chain && !Swordplay && Black > 0 && White > 0 && Black + White <= 12)
        {
            if (Swift && !Instant && !Accelerated) return 7561;
            if (Instant) return Fleche ? 7517u : Contre ? 7519u : 0;
        }
        if (burst && Vice <= 0 && (Level < 60 || ready || ManaficationIn <= 0 || chain || Swordplay)) return 7520;
        if (free && Prefulgence <= 0 && (Level < 100 || !ready || Black < 80 && White < 80)
            && (Buffed || EmboldenIn > 12 || burst)) return 7521;
        if (Level >= 100 && Prefulgence > 0 && (Buffed || EmboldenIn + 3 >= Prefulgence)) return 37007;
        if (Level >= 92 && Vice > 0) return 37005;
        if (Groups && Level >= 56 && Contre) return 7519;
        if (Level >= 45 && Fleche) return 7517;
        if (Level >= 56 && Contre) return 7519;
        if (Level >= 40 && Engagement) return 16527;
        if (!chain && !Instant && !ready && !Swordplay && !Accelerated && GrandTime <= 0)
        {
            if (Level >= 50 && Charges > 0 && (Groups || Charges >= 2 || Buffed || (!Fire && !Stone && EmboldenIn > 10))) return 7518;
            if (Level >= 18 && Swift && !Fire && !Stone) return 7561;
        }
        return 0;
    }

    public Guidance Decide()
    {
        if (Level <= 0) return default;
        if (Level == 1) return new(7504, 0, 0);
        uint next = Button(Combo) switch
        {
            7504 when Level >= 35 => 7512,
            7512 when Level >= 50 => 7516,
            7513 when Level >= 52 && Combo is 7530 or 37002 => 7513,
            _ => 0
        };
        bool finish = Level >= 68 && (Thunder == 7525 || Aero == 7526);
        bool follow = Level >= 80 && Jolt is 16530 or 25858;
        int cost = Level >= 50 ? 50 : Level >= 35 ? 35 : 20;
        bool ready = (!Groups || Level >= 52) && Black >= cost && White >= cost;
        uint secondary = Ability(next != 0 || finish || follow, ready);
        if (follow) return new(Groups ? 7509u : 7503u, secondary, 0);
        if (finish)
        {
            bool holy = White < Black;
            if (Fire != Stone && System.Math.Abs(White - Black) < 19) holy = Fire;
            bool useHoly = Level >= 70 && Aero == 7526 && (Thunder != 7525 || holy);
            if (Groups) return new(useHoly ? 16525u : 16524u, secondary, 0);
            return new(useHoly ? 7507u : 7505u, secondary, 0);
        }

        bool pool = Level >= 58 && Combat && !Buffed && EmboldenIn is > 0 and <= 12
            && Black < 85 && White < 85;
        // Finish an existing chain even when the player switches mode midway.
        bool continuing = next != 0;
        if (!continuing && (Swordplay || ready)) next = Groups ? 7513u : 7504u;
        bool close = next == 7513 ? MoulinetRange : InRange;
        bool spendInstant = (Instant || Accelerated) && !Swordplay && Combo == 0;
        if (next != 0 && close && (continuing || Swordplay || (!pool && !spendInstant)))
            return new(next, secondary, 0);

        if (Groups)
        {
            uint area = Level < 18 ? 7503u : Level >= 22 && White < Black ? 16525u : 16524u;
            if (Instant || Accelerated || Jolt == 37006) area = 7509;
            return new(area, secondary, close ? 0 : next);
        }

        uint spell = 7503;
        if (Level >= 96 && GrandTime is > 0 and < 3 && Jolt == 37006) spell = 7503;
        else if (Level >= 4 && (Instant || Accelerated || (Pull && !Fire && !Stone && !ready)))
        {
            bool aero = White < Black;
            if (Accelerated && Fire != Stone && System.Math.Abs(Black - White) < 20) aero = Fire;
            spell = Level >= 10 && aero ? 7507u : 7505u;
        }
        else if (Jolt != 37006)
        {
            bool preferStone = White < Black;
            if (StoneTime is > 0 and < 6 || FireTime is > 0 and < 6) preferStone = StoneTime < FireTime;
            if (Stone && Level >= 30 && (!Fire || preferStone) && White - Black < 25) spell = 7511;
            else if (Fire && Level >= 26 && Black - White < 25) spell = 7510;
        }
        return new(spell, secondary, close ? 0 : next);
    }
}
