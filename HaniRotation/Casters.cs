namespace HaniRotation;

// Derived from the current frame only. Never carry predictions across interruptions.
internal readonly record struct CastLookahead(uint Button, float Remaining)
{
    internal static CastLookahead Read(bool casting, uint action, float elapsed, float total, bool sameEnemy)
    {
        if (!casting || !float.IsFinite(total) || total <= 0 || !(elapsed >= total / 2 && elapsed <= total))
            return default;
        uint button = Jobs.Button(action);
        if (!sameEnemy && button is not (25798 or 34689 or 34690 or 34691)) return default;
        return new(button, total - elapsed);
    }

    internal float DotAtCompletion(JobId job, float duration) =>
        Button == Jobs.Probe(job) ? System.Math.Max(0, duration - Remaining) : duration;

    internal int HeartsAtCompletion(int level, int hearts) =>
        Button is 3576 or 159 && level >= 58 ? 3 : hearts;

    internal bool PetAtCompletion(bool present) => present || Button == 25798;

    internal Pictomancer After(Pictomancer state) => Button switch
    {
        34689 => state with { Creature = true },
        34690 => state with { Weapon = true },
        34691 => state with { Landscape = true },
        _ => state
    };
}

internal readonly record struct BlackMage(int Level, bool Aoe, uint Mp, bool Fire, bool Ice, int Hearts)
{
    public bool Thunder { get; init; }
    public bool Paradox { get; init; }
    public bool Firestarter { get; init; }
    public bool Star { get; init; }
    public bool Polyglot { get; init; }
    public bool TransposeReady { get; init; }
    public bool Manafont { get; init; }
    public bool LeyLines { get; init; }
    public bool Amplifier { get; init; }
    public Guidance Decide()
    {
        bool groups = Aoe && Level >= 18;
        uint cold = Aoe && Level >= 12 ? 25793u : Level >= 35 ? 154u : 142u;
        uint hot = groups ? 147u : Level >= 35 ? 152u : 141u;
        uint ability = Fire && Mp < 800 && Level >= 30 && Manafont ? 158u :
            Level >= 52 && LeyLines ? 3573u :
            Level >= 86 && Amplifier && !Polyglot && (Fire || Ice) ? 25796u : 0;
        uint spell;
        if (Level >= 100 && Fire && Star) return new(36989, 0, 0);
        else if (Thunder && Level >= 6) spell = groups && Level >= 26 ? 7447u : 144u;
        else if (Level >= 90 && Paradox && (Ice || Fire && Mp >= 1600) && !groups) spell = 141;
        else if (Level >= 70 && Polyglot) spell = groups || Level < 80 ? 7422u : 16507u;
        else if (Level < 2) spell = cold;
        else if (Ice)
        {
            if (groups && Level >= 40 && (Mp < 10000 || Level >= 58 && Hearts == 0)) spell = 159;
            else if (Level >= 58 && Hearts == 0) spell = 3576;
            else spell = Mp < 10000 ? cold : hot;
        }
        else if (!Fire) spell = Mp < 4000 ? cold : hot;
        else if (groups && Level >= 50 && Mp >= 800) spell = 162;
        else if (!groups && Level >= 42 && Firestarter) spell = 152;
        else if (ability == 158) return new(0, 158, 0);
        else if (Level is >= 4 and < 35 && Mp < (groups ? 4500 : 2400))
            return TransposeReady ? new(0, 149, 0) : new(cold, 0, 0);
        else if (Mp >= (groups ? 3000 : Hearts > 0 ? 800 : 1600))
            spell = groups ? 147u : Level >= 60 ? 3577u : 141u;
        else if (Level >= 72 && Mp >= 800) spell = 16505;
        else spell = cold;
        return new(spell, ability == 158 ? 0 : ability, 0);
    }
}

internal readonly record struct Summoner(int Level, bool Aoe)
{
    public bool Pet { get; init; }
    public bool Trance { get; init; }
    public bool Charge { get; init; }
    public bool Ruby { get; init; }
    public bool Topaz { get; init; }
    public bool Emerald { get; init; }
    public bool Attuned { get; init; }
    public bool Further { get; init; }
    public bool Stacks { get; init; }
    public bool Drain { get; init; }
    public bool Spend { get; init; }
    public bool Flash { get; init; }
    public bool Searing { get; init; }
    public bool Enkindle { get; init; }
    public bool FlowAbility { get; init; }
    public bool FlowSpell { get; init; }
    public Guidance Decide()
    {
        bool groups = Aoe && Level >= 26;
        uint filler = groups ? 16511u : 163u;
        uint skill = Level >= 66 && Searing ? 25801u :
            Level >= 96 && Flash ? 36991u :
            Level >= 70 && Enkindle ? 7429u :
            Level >= 60 && FlowAbility ? 25822u :
            Level >= 10 && Stacks && Spend ? (groups && Level >= 40 ? 3578u : 181u) :
            Level >= 10 && !Stacks && Drain ? (groups && Level >= 52 ? 16510u : 16508u) : 0;
        uint spell;
        if (Trance && Level >= 6) spell = filler;
        else if (Level >= 86 && FlowSpell) spell = 25822;
        else if (Attuned && Level >= 6) spell = groups ? 25884u : 25883u;
        else if (!Pet && Level >= 2) return new(25798, 0, 0);
        else if (Level >= 6 && Charge) spell = 25800;
        else if (Level >= 15 && Topaz) spell = 25803;
        else if (Level >= 22 && Emerald) spell = 25804;
        else if (Level >= 6 && Ruby) spell = 25802;
        else if (Level >= 62 && Further) spell = 7426;
        else spell = filler;
        return new(spell, skill, 0);
    }
}

// A single duplicate draw position can occur during movement. Discard stale samples.
internal struct MotifMovement
{
    private System.Numerics.Vector3? last;
    private long since, observed;

    public bool Stationary(System.Numerics.Vector3? position, long now)
    {
        if (position == null || position != last || now - observed > 500) since = now;
        last = position;
        observed = now;
        return position != null && now - since >= 100;
    }
}

internal readonly record struct Pictomancer(int Level, bool Aoe)
{
    internal static bool UseWhitePaint(int level, int paint) => paint > 0 && (paint >= 5 || level < 90);

    // Keep the blocked pick for diagnostics if no safe replacement exists.
    internal ActionCheck RecoverHoly(ActionCheck main, uint mp, bool stationary, System.Func<uint,ActionCheck> check)
    {
        if (main is not { Button: 34662, Adjusted: 34662, Result: Availability.Blocked } ||
            mp >= 300 || !stationary || Level < 80) return main;

        // Only the learned, concrete motif matching the empty canvas can replace Holy.
        if (!Creature && check(34689) is { Result: Availability.Ready, Adjusted: >= 34664 and <= 34667 } creature)
            return creature;
        if (!Weapon && check(34690) is { Result: Availability.Ready, Adjusted: 34668 } weapon)
            return weapon;
        if (!Landscape && check(34691) is { Result: Availability.Ready, Adjusted: 34669 } landscape)
            return landscape;
        return main;
    }

    internal static bool IsTimedSpell(uint id) =>
        id is >= 34653 and <= 34655 or >= 34659 and <= 34661 or 34663 or 34688;

    internal static bool ReadyByNextCast(float spell, float global) =>
        spell > 0 && global > 0 && spell <= global + 0.01f;

    public bool Creature { get; init; }
    public bool Weapon { get; init; }
    public bool Landscape { get; init; }
    public bool Portrait { get; init; }
    public bool Living { get; init; }
    public bool Steel { get; init; }
    public bool Scenic { get; init; }
    public bool Hammer { get; init; }
    public bool Subtractive { get; init; }
    public bool Palette { get; init; }
    public bool BlackPaint { get; init; }
    public bool Paint { get; init; }
    public bool Rainbow { get; init; }
    public bool Prism { get; init; }
    public Guidance Decide()
    {
        bool groups = Aoe && Level >= 25;
        uint skill = Level >= 70 && Landscape && Scenic ? 35349u :
            Level >= 30 && Portrait ? 34676u :
            Level >= 30 && Creature && Living ? 35347u :
            Level >= 50 && Weapon && Steel && !Hammer ? 35348u :
            Level >= 60 && Palette && !Subtractive ? 34683u : 0;
        uint spell = Level >= 100 && Prism ? 34681u :
            Level >= 92 && Rainbow ? 34688u :
            Level >= 50 && Hammer ? 34678u :
            Level >= 60 && Subtractive ? (groups ? 34659u : 34653u) :
            Level >= 90 && BlackPaint ? 34663u :
            Level >= 80 && Paint ? 34662u :
            Level >= 30 && !Creature ? 34689u :
            Level >= 50 && !Weapon ? 34690u :
            Level >= 70 && !Landscape ? 34691u :
            groups ? 34656u : 34650u;
        return new(spell, skill, 0);
    }
}
