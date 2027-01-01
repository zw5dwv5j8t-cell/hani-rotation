using System;
using System.Numerics;
using Dalamud.Configuration;

namespace HaniRotation;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public bool Enabled { get; set; } = true;
    public bool OtherJobsPvpEnabled { get; set; }
    public bool RedMagePvpEnabled { get; set; }
    public bool DamageDiagnostics { get; set; }
    public bool AutoReport { get; set; }
    public bool Pulse { get; set; } = true;
    private int sizePercent = 100, borderPixels = 2, glowPercent = 75;
    public int SizePercent { get => sizePercent; set => sizePercent = Math.Clamp(value, 70, 120); }
    public int BorderPixels { get => borderPixels; set => borderPixels = Math.Clamp(value, 1, 5); }
    public int GlowPercent { get => glowPercent; set => glowPercent = Math.Clamp(value, 0, 100); }
    public void ResetSliders() => (SizePercent, BorderPixels, GlowPercent) = (100, 2, 75);
    public bool MitigationEnabled { get; set; }
    public bool SkipCovered { get; set; } = true;
    public bool PreShield { get; set; } = true;
    public bool ShowIncoming { get; set; } = true;
    public bool ExtraGlow { get; set; } = true;
    private int warning = 4;
    public int WarningSeconds { get => warning; set => warning = Math.Clamp(value, 1, 10); }
    public static Vector4 DefaultMitigation => new(.75f, .34f, 1, 1);
    public Vector4 MitigationColor { get; set; } = DefaultMitigation;
    public bool Aoe { get; set; }
    public bool Regeneration { get; set; } = true;
    public bool Shields { get; set; } = true;
    private int regenHp = 90, shieldHp = 85, refresh = 3;
    public int RegenHp { get => regenHp; set => regenHp = Math.Clamp(value, 1, 100); }
    public int ShieldHp { get => shieldHp; set => shieldHp = Math.Clamp(value, 1, 100); }
    public int RefreshSeconds { get => refresh; set => refresh = Math.Clamp(value, 0, 10); }
    public static Vector4 DefaultHealing => new(1, .87f, .08f, 1);
    public static Vector4 DefaultEmergency => new(1, .14f, .18f, 1);
    public static Vector4 DefaultPreventive => new(.05f, .95f, 1, 1);
    public Vector4 HealingColor { get; set; } = DefaultHealing;
    public Vector4 EmergencyColor { get; set; } = DefaultEmergency;
    public Vector4 PreventiveColor { get; set; } = DefaultPreventive;
    public bool EsunaLocked { get; set; } = true;
    public bool ReportEsuna { get; set; }
    public bool EsunaEnabled { get; set; } = true;
    public Vector2 EsunaPosition { get; set; } = new(.5f, .35f);
    public static Vector4 EsunaColor => new(.45f, 1f, .96f, 1f);
    public bool HealingEnabled { get; set; }
    public bool PartyHighlights { get; set; } = true;
    public bool GroupHealing { get; set; } = true;
    private int tank = 70, party = 60, emergency = 30, group = 70, minimum = 3;
    public int TankHp { get => tank; set => tank = Math.Clamp(value, 1, 100); }
    public int PartyHp { get => party; set => party = Math.Clamp(value, 1, 100); }
    public int EmergencyHp { get => emergency; set => emergency = Math.Clamp(value, 1, 100); }
    public int GroupHp { get => group; set => group = Math.Clamp(value, 1, 100); }
    public int GroupMinimum { get => minimum; set => minimum = Math.Clamp(value, 2, 8); }
    public Vector4 Primary { get; set; } = DefaultPrimary;
    public Vector4 Secondary { get; set; } = DefaultSecondary;
    public Vector4 Melee { get; set; } = DefaultMelee;
    public static Vector4 DefaultPrimary => new(0.20f, 0.95f, 0.35f, 1f);
    public static Vector4 DefaultSecondary => new(0.20f, 0.55f, 1f, 1f);
    public static Vector4 DefaultMelee => new(1f, 0.55f, 0.10f, 1f);
}

// Keep live previews in memory until the edit ends, including close or unload.
internal sealed class PendingSettings(Action save)
{
    private bool dirty;
    public void Changed() => dirty = true;

    public void Flush()
    {
        if (!dirty) return;
        save();
        dirty = false;
    }
}
