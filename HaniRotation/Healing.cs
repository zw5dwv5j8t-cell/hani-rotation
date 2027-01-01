using System;
using System.Numerics;

namespace HaniRotation;

internal readonly record struct Patient(uint Id, int Row, float Hp, bool Tank, float Distance,
    bool Regen = false, bool Shield = false, float FairyDistance = float.PositiveInfinity, bool Dispellable = false);
internal readonly record struct Heal(uint Action, int Rows, bool Emergency, bool Preventive = false)
{
    public bool ReservesEukrasia(uint adjusted) =>
        (Preventive && Action is 24290 or 24284 or 24286) ||
        (Action == 24284 && adjusted == 24291) ||
        (Action == 24286 && adjusted is 24292 or 37034);

    public static uint ResolveWarning(uint button, bool emergencyShield) =>
        emergencyShield && button is 24290 or 24286 ? 0 : button;

    public (Heal Heal, Guidance Damage) ResolveShield(bool reserved, uint warning, Guidance damage)
    {
        if (!reserved && warning is not (24290 or 24286)) return (this, damage);
        // Group mitigation outranks a non-emergency single shield. Keep compatible weaves.
        var pick = reserved && warning == 24286 && Action != 24286 ? default : this;
        return (pick, new Guidance(0, damage.Secondary, 0));
    }

    public Vector4 Color(Configuration c) => Emergency ? c.EmergencyColor :
        Preventive ? c.PreventiveColor : c.HealingColor;
}

internal readonly record struct EsunaNotice(uint Id, string Name, int More)
{
    public string Label => $"Esuna needed — {Name}" + (More > 0 ? $" (+{More} more)" : "");
}

internal static class Healing
{
    public const uint Esuna = 7568;
    public static (uint Id, int More) CleanseTarget(ReadOnlySpan<Patient> members, JobId job, int level, Func<uint, uint, bool> ready)
    {
        if (level < 10 || Probe(job) == 0) return default;
        Patient best = default;
        int count = 0;
        foreach (var m in members)
        {
            if (!m.Dispellable || m.Id == 0 || !(m.Hp > 0 && m.Hp <= 100 && m.Distance <= 30) ||
                !ready(Esuna, m.Id)) continue;
            count++;
            if (best.Id == 0 || m.Hp < best.Hp) best = m;
        }
        return count == 0 ? default : (best.Id, count - 1);
    }

    public static uint Probe(JobId job) => job switch
    {
        JobId.WhiteMage => 120, JobId.Scholar => 190, JobId.Astrologian => 3594, JobId.Sage => 24284,
        _ => 0
    };

    public static bool IsAbility(uint action) => action is 140 or 3570 or 189 or 3583 or 3614 or 16553 or 24296 or 24299 or 24303
        or 7432 or 16537 or 16556 or 24288;

    public static bool IsRegen(uint id) => id is 158 or 150 or 3880 or 315 or 1874 or 835 or 836 or 3894 or 1879 or 2617 or 2620;
    public static bool IsShield(uint id) => id is 1218 or 297 or 1918 or 1917 or 1889 or 2607 or 2608 or 2609;

    // Rows 0–7 are players, 8–14 are Duty Support / Trust companions.
    public static Heal Choose(ReadOnlySpan<Patient> members, Configuration config, uint self,
        JobId job, int level, bool resource, Func<uint, uint, bool> ready, bool primed = false)
    {
        Patient lowest = default, regenTank = default, shieldTank = default;
        int regenRows = 0, shieldRows = 0, unshielded = 0, withoutRegen = 0;
        int rows = 0;
        foreach (var m in members)
        {
            if (m.Id == 0 || !(m.Hp > 0 && m.Hp < 100) || !(m.Distance <= 30)) continue;
            if (config.GroupHealing && m.Distance <= 20 && m.Hp <= config.GroupHp)
            {
                rows |= 1 << m.Row;
                if (!m.Shield) unshielded |= 1 << m.Row;
                if (!m.Regen) withoutRegen |= 1 << m.Row;
            }
            if (config.Regeneration && !m.Regen && m.Hp <= config.RegenHp)
            {
                if (m.Tank && (regenTank.Id == 0 || m.Hp < regenTank.Hp)) regenTank = m;
                float distance = job == JobId.Scholar ? m.FairyDistance : m.Distance;
                if (distance <= (job == JobId.Sage && level >= 60 ? 30 : 20)) regenRows |= 1 << m.Row;
            }
            if (config.Shields && !m.Shield && m.Hp <= config.ShieldHp)
            {
                if (m.Tank && (shieldTank.Id == 0 || m.Hp < shieldTank.Hp)) shieldTank = m;
                if (m.Distance <= 20) shieldRows |= 1 << m.Row;
            }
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
            uint group = job switch
            {
                JobId.WhiteMage => level >= 76 && resource && ready(16534, self) ? 16534u
                    : level >= 10 && ready(124, self) ? 124u : 0u,
                JobId.Scholar => level >= 52 && resource && ready(3583, self) ? 3583u
                    : config.Shields && Enough(unshielded) && level >= 35 && ready(186, self) ? 186u : 0u,
                JobId.Astrologian => config.Regeneration && Enough(withoutRegen) && level >= 60 && ready(16553, self) ? 16553u
                    : level >= 10 && ready(3600, self) ? 3600u : 0u,
                JobId.Sage => level >= 52 && resource && ready(24299, self) ? 24299u
                    : level >= 10 && ready(24286, self) ? 24286u : 0u,
                _ => 0u
            };
            if (group != 0) return new(group, rows, false);
        }
        if (critical) return default;
        if (lowest.Id != 0)
        {
            var direct = Single();
            if (direct.Action != 0) return direct;
        }

        // Only spend group maintenance cooldowns for enough uncovered members.
        if (config.GroupHealing && Enough(shieldRows) && job == JobId.Sage && primed &&
            ready(24286, self)) return new(24286, shieldRows, false, true);
        if (primed && job == JobId.Sage && shieldTank.Id != 0 && ready(24284, shieldTank.Id))
            return new(24284, 1 << shieldTank.Row, false, true);
        if (config.GroupHealing && Enough(regenRows))
        {
            uint hot = job switch
            {
                JobId.WhiteMage when level >= 50 => 133,
                JobId.Scholar when level >= 20 => 16537,
                JobId.Astrologian when level >= 40 => 3601,
                JobId.Sage when level >= 20 => 24288,
                _ => 0
            };
            if (hot != 0 && ready(hot, self)) return new(hot, regenRows, false, true);
        }
        if (config.GroupHealing && Enough(shieldRows))
        {
            if (job == JobId.Scholar && level >= 35 && ready(186, self)) return new(186, shieldRows, false, true);
            if (job == JobId.Sage && level >= 30 && !primed && ready(24290, self)) return new(24290, shieldRows, false, true);
        }
        if (regenTank.Id != 0)
        {
            uint hot = job == JobId.WhiteMage && level >= 35 ? 137u :
                job == JobId.Astrologian && level >= 34 ? 3595u : 0u;
            if (hot != 0 && ready(hot, regenTank.Id)) return new(hot, 1 << regenTank.Row, false, true);
        }
        if (shieldTank.Id == 0) return default;
        uint shield = job switch
        {
            JobId.WhiteMage when level >= 66 => 7432,
            JobId.Scholar when level >= 30 => 185,
            JobId.Astrologian when level >= 74 => 16556,
            JobId.Sage when level >= 30 && !primed => 24290,
            _ => 0
        };
        return shield != 0 && ready(shield, shield == 24290 ? self : shieldTank.Id)
            ? new(shield, 1 << shieldTank.Row, false, true) : default;

        bool Enough(int mask) => BitOperations.PopCount((uint)mask) >= config.GroupMinimum;

        Heal Single()
        {
            uint id = lowest.Id;
            uint action = job switch
            {
                JobId.Scholar => level >= 45 && resource && ready(189, id) ? 189u
                    : config.Shields && !lowest.Shield && level >= 30 && ready(185, id) ? 185u
                    : level >= 4 && ready(190, id) ? 190u : 0u,
                JobId.Astrologian => level >= 15 && ready(3614, id) ? 3614u
                    : level >= 26 && ready(3610, id) ? 3610u
                    : level >= 2 && ready(3594, id) ? 3594u : 0u,
                JobId.Sage => level >= 62 && resource && (critical || lowest.Tank) && ready(24303, id) ? 24303u
                    : level >= 45 && resource && ready(24296, id) ? 24296u
                    : level >= 2 && ready(24284, id) ? 24284u : 0u,
                JobId.WhiteMage => critical && level >= 50 && ready(140, id) ? 140u
                    : level >= 60 && ready(3570, id) ? 3570u
                    : level >= 52 && resource && ready(16531, id) ? 16531u
                    : level >= 30 && ready(135, id) ? 135u
                    : level >= 2 && ready(120, id) ? 120u : 0u,
                _ => 0u
            };
            return action == 0 ? default : new(action, 1 << lowest.Row, critical);
        }
    }
}
