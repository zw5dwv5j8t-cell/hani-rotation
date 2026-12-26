namespace HaniRotation;

internal readonly record struct Guidance(uint Primary, uint Secondary, uint Approach);

internal readonly record struct Rotation(int Level, int Black, int White, bool Instant,
    bool Fire, bool Stone, bool InRange, bool Swordplay, uint Combo, uint Jolt,
    uint Thunder, uint Aero, bool Fleche, bool Contre)
{
    // Match the permanent hotbar button even when the game transforms its action.
    public static uint Button(uint id) => id switch
    {
        7524 or 37004 or 16530 or 25858 or 37006 => 7503,
        25855 or 7525 => 7505,
        25856 or 7526 => 7507,
        7527 => 7504, 7528 => 7512, 7529 => 7516,
        _ => id
    };

    public Guidance Decide()
    {
        if (Level == 1) return new(7504, 0, 0);
        uint secondary = Level >= 45 && Fleche ? 7517u : Level >= 56 && Contre ? 7519u : 0;
        uint next = Combo switch
        {
            7504 or 7527 when Level >= 35 => 7512,
            7512 or 7528 when Level >= 50 => 7516,
            _ => 0
        };
        if (Jolt is 16530 or 25858) return new(7503, secondary, 0);
        if (Thunder == 7525 || Aero == 7526)
            return new(Aero == 7526 && (Thunder != 7525 || White < Black || (Fire && !Stone)) ? 7507u : 7505u, secondary, 0);

        int cost = Level >= 50 ? 50 : Level >= 35 ? 35 : 20;
        if (next == 0 && (Swordplay || (Black >= cost && White >= cost))) next = 7504;
        if (next != 0 && InRange) return new(next, secondary, 0);

        uint spell = 7503;
        if (Instant && Level >= 4) spell = Level >= 10 && White < Black ? 7507u : 7505u;
        else if (Jolt != 37006)
        {
            if (Stone && Level >= 30 && (!Fire || White < Black)) spell = 7511;
            else if (Fire && Level >= 26) spell = 7510;
        }
        return new(spell, secondary, next);
    }
}
