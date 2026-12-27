namespace HaniRotation;

// Offensive priorities only. The player controls pulls, positioning, stance and mitigation.
internal readonly record struct Tank(int Level, bool Aoe, uint Combo)
{
    public uint SpiritsOrCircle(bool spirits, bool circle) =>
        spirits && (!Aoe || !circle) ? 29u : circle ? 23u : 0;

    public Guidance Paladin(uint mp, bool blades, bool goring, bool holy, bool oath, uint ability)
    {
        bool groups = Aoe && Level >= 6;
        uint action = Level >= 80 && blades && mp >= 1000 ? 16459u :
            Level >= 54 && goring ? 3538u :
            Level >= 64 && holy && mp >= 1000 ? (groups && Level >= 72 ? 16458u : 7384u) :
            Level >= 76 && oath && !groups ? 16460u :
            groups ? (Level >= 40 && Combo == 7381 ? 16457u : 7381u) :
            Level >= 26 && Combo == 15 ? 21u : Level >= 4 && Combo == 9 ? 15u : 9u;
        return new(action, ability, 0);
    }

    public Guidance Warrior(int beast, float tempest, bool release, bool chaos, bool ruin, uint ability)
    {
        bool groups = Aoe && Level >= 10;
        // Before Inner Chaos unlocks, Chaotic Cyclone is the only Nascent Chaos spender.
        uint action = Level >= 100 && ruin ? 25753u :
            Level >= 72 && chaos && beast >= 50 && (groups || Level < 80) ? 51u :
            Level >= 35 && (beast >= 50 || Level >= 70 && release) ? (groups && Level >= 45 ? 51u : 49u) :
            groups ? (Level >= 40 && Combo == 41 ? 16462u : 41u) :
            Level >= 50 && Combo == 37 && tempest <= 10 ? 45u :
            Level >= 26 && Combo == 37 ? 42u : Level >= 4 && Combo == 31 ? 37u : 31u;
        return new(action, ability, 0);
    }

    public uint Darkness(uint mp, bool arts)
    {
        // Leave enough MP for The Blackest Night once learned.
        if (Level < 30 || (!arts && mp < (Level >= 70 ? 6000 : 3000))) return 0;
        return Aoe || Level < 40 ? 16466u : 16467u;
    }

    public Guidance DarkKnight(int blood, bool delirium, bool scorn, uint ability)
    {
        bool groups = Aoe && Level >= 6;
        uint action = Level >= 100 && scorn ? 36932u :
            Level >= 62 && (blood >= 50 || Level >= 68 && delirium) ? (groups && Level >= 64 ? 7391u : 7392u) :
            groups ? (Level >= 40 && Combo == 3621 ? 16468u : 3621u) :
            Level >= 26 && Combo == 3623 ? 3632u : Level >= 2 && Combo == 3617 ? 3623u : 3617u;
        return new(action, ability, 0);
    }

    // Keep hotbar matching on the base button, even when checking the upgrade directly.
    public static uint ZoneAction(int level) => level >= 80 ? 16165u : 16144u;

    public uint ZoneOrBowShock(bool zone, bool bow) =>
        zone && (!Aoe || !bow) ? 16144u : bow ? 16159u : 0u;

    public Guidance Gunbreaker(int ammo, uint chain, bool reign, bool sonic, bool gnash, bool doubleDown, uint ability)
    {
        bool groups = Aoe && Level >= 10;
        bool save = Level >= 90 && doubleDown && ammo < 2;
        uint action = Level >= 60 && chain is 16147 or 16150 ? 16146u :
            Level >= 100 && (reign || chain is 36938 or 36939) ? 36937u :
            Level >= 90 && doubleDown && ammo >= 2 ? 25760u :
            Level >= 54 && sonic ? 16153u :
            Level >= 60 && !groups && gnash && ammo > 0 && !save ? 16146u :
            Level >= 30 && ammo > 0 && !save ? (groups && Level >= 72 ? 16163u : 16162u) :
            groups ? (Level >= 40 && Combo == 16141 ? 16149u : 16141u) :
            Level >= 26 && Combo == 16139 ? 16145u : Level >= 4 && Combo == 16137 ? 16139u : 16137u;
        return new(action, ability, 0);
    }
}
