namespace HaniRotation;

internal readonly record struct Healer(int Level, bool Aoe, float Dot, uint Lucid = 0, float Distance = 0)
{
    internal static bool IsDot(JobId job, uint id, uint source, uint player) => source == player && job switch
    {
        JobId.WhiteMage => id is 143 or 144 or 1871,
        JobId.Scholar => id is 179 or 189 or 1895,
        JobId.Astrologian => id is 838 or 843 or 1881,
        JobId.Sage => id is 2614 or 2615 or 2616 or 3897,
        _ => false
    };

    internal Guidance WhiteMage(bool misery, bool glareIV, bool presence, bool assize) =>
        new(Level >= 74 && misery ? 16535u : Level >= 92 && glareIV ? 37009u :
            Aoe && Level >= 45 ? 139u : Level >= 4 && Dot <= 3 ? 121u : 119u,
            Level >= 30 && presence && !glareIV ? 136u : Level >= 56 && assize && Distance <= Jobs.Radius(3571) ? 3571u : Lucid, 0);

    internal Guidance Scholar(bool impact, bool chain, bool flow) =>
        new(Aoe && Level >= 46 ? 16539u : Level >= 2 && Dot <= 3 ? 17864u : 17869u,
            Level >= 92 && impact ? 37012u : Level >= 66 && chain ? 7436u :
            Level >= 45 && flow ? 166u : Lucid, 0);

    internal Guidance Astrologian(bool oracle, bool divination, bool lord) =>
        new(Aoe && Level >= 45 ? 3615u : Level >= 4 && Dot <= 3 ? 3599u : 3596u,
            Level >= 92 && oracle ? 37029u : Level >= 50 && divination ? 16552u :
            Level >= 70 && lord && Distance <= Jobs.Radius(7444) ? 37022u : Lucid, 0);

    internal Guidance Sage(bool eukrasia, bool phlegma, bool sting, bool psyche)
    {
        bool group = Aoe && Level >= 46;
        bool refresh = Dot <= 3 && Level >= (group ? 82 : 30);
        // Leave an already primed shield alone when no damage refresh is due.
        if (eukrasia && !refresh) return default;
        uint spell = refresh ? !eukrasia ? 24290u : group ? 24297u : 24283u :
            Level >= 26 && phlegma ? 24289u : group && Level >= 66 && sting ? 24304u :
            group ? 24297u : 24283u;
        return new(spell, Level >= 92 && psyche ? 37033u : Lucid, 0);
    }
}
