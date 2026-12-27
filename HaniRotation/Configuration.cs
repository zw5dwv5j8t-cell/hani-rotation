using System;
using System.Numerics;
using Dalamud.Configuration;

namespace HaniRotation;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public bool Enabled { get; set; } = true;
    public bool Pulse { get; set; } = true;
    public bool Aoe { get; set; }
    public Vector4 Primary { get; set; } = DefaultPrimary;
    public Vector4 Secondary { get; set; } = DefaultSecondary;
    public Vector4 Melee { get; set; } = DefaultMelee;
    public static Vector4 DefaultPrimary => new(0.20f, 0.95f, 0.35f, 1f);
    public static Vector4 DefaultSecondary => new(0.20f, 0.55f, 1f, 1f);
    public static Vector4 DefaultMelee => new(1f, 0.55f, 0.10f, 1f);
}
