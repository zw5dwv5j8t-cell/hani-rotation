using System;
using System.Numerics;

namespace HaniRotation;

internal readonly record struct Patient(uint Id, int Row, float Hp, bool Tank, float Distance);
internal readonly record struct Heal(uint Action, int Rows, bool Emergency)
{
    public Vector4 Color => Emergency ? new(1, .14f, .18f, 1) : new(1, .87f, .08f, 1);
}

internal static class Healing
{
    // Rows 0–7 are players, 8–14 are Duty Support / Trust companions.
    public static Heal Choose(ReadOnlySpan<Patient> members, Configuration config, uint self,
        int level, bool lily, Func<uint, uint, bool> ready)
    {
        Patient lowest = default;
        int rows = 0;
        foreach (var m in members)
        {
            if (m.Id == 0 || !(m.Hp > 0 && m.Hp < 100) || !(m.Distance <= 30)) continue;
            if (config.GroupHealing && m.Distance <= 20 && m.Hp <= config.GroupHp)
                rows |= 1 << m.Row;
            if (m.Hp <= Math.Max(config.EmergencyHp, m.Tank ? config.TankHp : config.PartyHp)
                && (lowest.Id == 0 || m.Hp < lowest.Hp)) lowest = m;
        }

        bool critical = lowest.Id != 0 && lowest.Hp <= config.EmergencyHp;
        if (critical)
        {
            var rescue = Single();
            if (rescue.Action != 0) return rescue;
        }
        if (BitOperations.PopCount((uint)rows) >= config.GroupMinimum)
        {
            if (level >= 76 && lily && ready(16534, self)) return new(16534, rows, false);
            if (level >= 10 && ready(124, self)) return new(124, rows, false);
        }
        return lowest.Id == 0 || critical ? default : Single();

        Heal Single()
        {
            uint id = lowest.Id;
            uint action = critical && level >= 50 && ready(140, id) ? 140u
                : level >= 60 && ready(3570, id) ? 3570u
                : level >= 52 && lily && ready(16531, id) ? 16531u
                : level >= 30 && ready(135, id) ? 135u
                : level >= 2 && ready(120, id) ? 120u : 0u;
            return action == 0 ? default : new(action, 1 << lowest.Row, critical);
        }
    }
}
