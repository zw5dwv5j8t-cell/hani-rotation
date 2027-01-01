namespace HaniRotation;

// IDs are the PvP actions, never the PvE equivalents. Readiness is supplied by the client.
internal record struct RedMagePvp
{
    internal const uint Jolt = 41486, Impact = 41487, Riposte = 41488, Zwerchhau = 41489,
        Redoublement = 41490, Scorch = 41491, Resolution = 41492, Thorns = 41493,
        Embolden = 41494, Prefulgence = 41495, Forte = 41496, Cross = 41498,
        Guard = 29054, Purify = 29056, Recuperate = 29711;

    internal static uint Base(uint id) => id switch
    {
        Impact => Jolt, Zwerchhau or Redoublement or Scorch => Riposte,
        Thorns => Forte, Prefulgence => Embolden,
        Jolt or Riposte or Resolution or Embolden or Forte or Cross or Guard or Purify or Recuperate => id,
        _ => 0
    };

    internal static uint SwordStep(uint adjusted, uint previous) => adjusted == Riposte ? previous switch
    {
        Riposte => Zwerchhau, Zwerchhau => Redoublement, Redoublement => Scorch, _ => adjusted
    } : adjusted;

    internal static uint Display(uint command, uint adjusted, uint apparent, bool combo)
    {
        if (combo && Base(apparent) == Riposte) return apparent;
        return Base(command) != 0 && Base(adjusted) == Base(command) ? adjusted : 0;
    }

    // Preview only shared-recast follow-ups. Never bypass a separate cooldown.
    internal static bool PreviewGcd(uint id, int group) => group == 57 &&
        id is Jolt or Impact or Zwerchhau or Redoublement or Scorch or Prefulgence;

    internal Guidance CastPreview(uint cast, float remaining, bool sameEnemy, bool clear) =>
        cast == Jolt && remaining is >= 0 and <= 0.75f && sameEnemy && clear &&
        !Protected && !Controlled && !EnemyGuard ? new(Impact,0,0) : default;

    internal static uint PreviewButton(uint button, uint next) =>
        button == Jolt && next == Impact ? Impact : button;

    internal static bool Guarded(uint status) => status is 3054 or 3673;
    internal static bool Cleansable(uint status) => status is 1343 or 1344 or 1345 or 1347 or 3219 or 3085;
    internal bool Protected, Controlled, EnemyGuard, Finisher, Stationary, Combat;
    internal uint Hp, MaxHp, Mp, Spell, Sword, Buff, Barrier, DistantSpell;
    internal bool CanCleanse, CanHeal, CanGuard, CanSilence, CanCross;

    // Native 565 takes precedence over the hitbox estimate, as in PvE.
    internal void CheckSpellRange(uint id, uint status, long? range, float distance, float reach)
    {
        if (id is Jolt or Impact && !Protected && !Controlled && !EnemyGuard &&
            Guidance.Check(id,status,distance,reach,range) == Availability.Distant)
            DistantSpell = id;
    }

    // A missing ready button is actionable even when the only cue is a defense.
    // Only diagnose a blocked filler when a cast would otherwise be appropriate.
    internal bool ExpectSpell(uint adjusted) => !Protected && !Controlled && !EnemyGuard &&
        (adjusted == Impact || Stationary);

    internal Guidance Decide()
    {
        if (Protected || MaxHp == 0 || Hp == 0) return default;
        if (Controlled && Mp >= 2000 && CanCleanse) return new(Purify,0,0);
        if (Combat && Hp * 100L <= MaxHp * 25L && CanGuard) return new(Guard,0,0);
        if (MaxHp >= Hp + 16000L && Mp >= 2000 && CanHeal) return new(Recuperate,0,0);
        if (Combat && Hp * 100L <= MaxHp * 60L && Barrier == Forte) return new(Forte,0,0);
        if (EnemyGuard) return Sword is Riposte or Zwerchhau or Redoublement ? new(Sword,0,0) : default;
        uint main = Sword switch
        {
            Scorch or Zwerchhau or Redoublement => Sword,
            _ when CanCross && Finisher => Cross,
            _ when Buff == Prefulgence => Prefulgence,
            _ when Spell == Impact => Impact,
            Riposte => Riposte,
            _ when CanSilence => Resolution,
            _ when (Stationary || !Combat) && Spell == Jolt => Jolt,
            _ => 0
        };
        uint extra = Barrier == Thorns ? Thorns :
            Buff == Embolden && main != 0 && (Combat || Sword == Riposte) ? Embolden : 0;
        return new(main,extra,main == 0 && !Controlled ? DistantSpell : 0);
    }
}
