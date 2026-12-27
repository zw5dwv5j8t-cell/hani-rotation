using System;

namespace HaniRotation;

internal static class Mitigation
{
    public static bool Window(uint id, float left, Configuration c) =>
        c.MitigationEnabled && left > 0 && left <= c.WarningSeconds && Raidwides.Known(id);

    public static bool Enemy(uint action) => action is 7549 or 7560 or 7535;
    public static bool Gcd(uint action) => action is 186 or 24290 or 24286 or 3601;

    // Check debuffs on the caster and party buffs on the local recipient.
    public static uint Pick(JobId job, float left, Configuration c, Func<uint, bool> ready,
        Func<uint, bool> enemy, Func<uint, bool> self, bool primed)
    {
        bool Covered(uint status) => c.SkipCovered && self(status);
        uint Debuff(uint action, uint status) =>
            !(c.SkipCovered && enemy(status)) && ready(action) ? action : 0;
        bool barrier = Covered(297) || Covered(2609) || Covered(2607);
        switch (job)
        {
            case JobId.Monk or JobId.Dragoon or JobId.Ninja or JobId.Samurai or JobId.Reaper or JobId.Viper:
                return Debuff(7549, 1195);
            case JobId.BlackMage or JobId.Summoner or JobId.RedMage or JobId.Pictomancer:
                return Debuff(7560, 1203);
            case JobId.Paladin or JobId.Warrior or JobId.DarkKnight or JobId.Gunbreaker:
                return Debuff(7535, 1193);
            case JobId.Bard or JobId.Dancer or JobId.Machinist:
                if (Covered(1934) || Covered(1826) || Covered(1951)) return 0;
                uint song = job == JobId.Bard ? 7405u : job == JobId.Dancer ? 16012u : 16889u;
                return ready(song) ? song : 0;
            case JobId.WhiteMage:
                if (Covered(3903) || Covered(1872) || Covered(1873)) return 0;
                if (c.PreShield && self(3881) && ready(37011)) return 37011;
                return ready(16536) ? 16536u : 0;
            case JobId.Scholar:
                if (Covered(299) || Covered(2618)) return 0;
                if (ready(188)) return 188;
                return c.PreShield && !barrier && left > 2.3f && ready(186) ? 186u : 0;
            case JobId.Astrologian:
                if (Covered(849) || Covered(3896) || Covered(1921)) return 0;
                if (self(3895) && ready(37031)) return 37031;
                if (c.PreShield && self(1892) && left > 2.3f && ready(3601)) return 3601;
                if (ready(3613)) return 3613;
                // Neutral Sect needs a follow-up to mitigate.
                return !self(1892) && left > 1.5f && ready(16559) ? 16559u : 0;
            case JobId.Sage:
                if (Covered(2618) || Covered(299) || Covered(3003)) return 0;
                if (ready(24298)) return 24298;
                if (ready(24310)) return 24310;
                if (!c.PreShield || barrier) return 0;
                if (primed) return ready(24286) ? 24286u : 0;
                return left > 1.5f && ready(24290) ? 24290u : 0;
            default: return 0;
        }
    }
}
