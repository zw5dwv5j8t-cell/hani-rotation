using System;
using System.Numerics;
using HaniRotation;
using Newtonsoft.Json;

namespace Dalamud.Configuration { public interface IPluginConfiguration { int Version { get; set; } } }

internal static class Program
{
    private static void Main()
    {
        UpdateChecks.Run();
        GapChecks.Run();
        PvpChecks.Run();
        HealingChecks.Run();
        MitigationChecks.Run();
        AuditChecks.Run();
        CasterChecks.Run();
        PreviewChecks.Run();
        RangedChecks.Run();
        MeleeChecks.Run();
        HealerChecks.Run();
        TankChecks.Run();
        var settings = JsonConvert.DeserializeObject<Configuration>("{\"Pulse\":false}")!;
        if ((settings.SizePercent, settings.BorderPixels, settings.GlowPercent) != (100, 2, 75))
            throw new Exception("Legacy slider defaults failed");
        settings.SizePercent = 140;
        settings.BorderPixels = 0;
        settings.GlowPercent = -5;
        settings = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(settings))!;
        if ((settings.SizePercent, settings.BorderPixels, settings.GlowPercent) != (120, 1, 0))
            throw new Exception("Slider persistence or limits failed");
        settings.ResetSliders();
        if (settings.Pulse || (settings.SizePercent, settings.BorderPixels, settings.GlowPercent) != (100, 2, 75))
            throw new Exception("Slider reset failed");
        foreach (int percent in new[] { 70, 100, 120 })
        foreach (int border in new[] { 1, 2, 5 })
        {
            if (!HighlightBounds.TryFit(Vector2.Zero, new Vector2(40), 1, out var ring, percent, border) ||
                ring.Thickness != border || Vector2.Distance(ring.Min + ring.Max, new Vector2(40)) > .001f ||
                MathF.Abs(ring.Max.X - ring.Min.X + border + 4 - .4f * percent) > .001f)
                throw new Exception("Slider geometry failed");
            for (int i = -150; i <= 1000; i++)
            {
                var point = ring.Edge(i / 1000f);
                if (!Vector2.GreaterThanOrEqualAll(point, ring.Min - new Vector2(.001f)) ||
                    !Vector2.LessThanOrEqualAll(point, ring.Max + new Vector2(.001f)) ||
                    Vector2.Distance(point, ring.Edge((i + 1) / 1000f)) > .25f)
                    throw new Exception("Glimmer left the border or jumped");
            }
        }
        Console.WriteLine("Slider settings and glimmer geometry passed");
        if (HighlightBounds.Brightness(0) != 1f || HighlightBounds.Brightness(.7) != .7f ||
            HighlightBounds.Brightness(1.4) != 1f || !new Configuration().Pulse ||
            JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(new Configuration { Pulse = false }))!.Pulse)
            throw new Exception("Pulse timing or preference failed");
        if (HighlightBounds.Layers != 4) throw new Exception("Glow layer count changed");
        foreach (float scale in new[] { .6f, .8f, 1f, 1.2f, 1.5f, 2f })
        for (int layer = 0; layer < HighlightBounds.Layers; layer++)
        {
            var pos = new Vector2(102.5f, 46);
            var size = new Vector2(40, 40) * scale;
            if (!HighlightBounds.TryFit(pos, size, layer, out var frame) || frame.Thickness != 2f ||
                frame.Min != pos + new Vector2(2 + layer) ||
                !Vector2.GreaterThanOrEqualAll(frame.Min - new Vector2(frame.Thickness / 2), pos) ||
                !Vector2.LessThanOrEqualAll(frame.Max + new Vector2(frame.Thickness / 2), pos + size) ||
                Vector2.Distance((frame.Min + frame.Max) / 2, pos + size / 2) > .001f)
                throw new Exception("Highlight outside icon");
        }
        Console.WriteLine("Six highlight scales passed");
        var start = new Rotation(100, 0, 0, false, false, false, false, false, 0, 37004, 25855, 25856, true, true) { Combat = true, Weave = true, EmboldenIn = 60, ManaficationIn = 60 };
        static void Check(Rotation state, uint primary, uint secondary = 7517, uint approach = 0)
        {
            if (state.Decide() != new Guidance(primary, secondary, approach)) throw new Exception(state.ToString());
        }
        Check(start, 7503);
        Check(start with { Instant = true, Black = 8, Fleche = false }, 7507, 7519);
        Check(start with { Fire = true, Stone = true, White = 8 }, 7510);
        Check(start with { Level = 4, Instant = true, Black = 8 }, 7505, 0);
        var ready = start with { Black = 50, White = 50 };
        Check(ready, 7503, 7517, 7504);
        Check(ready with { InRange = true }, 7504);
        Check(start with { Combo = 7527, InRange = true }, 7512);
        Check(start with { Combo = 7528, InRange = true }, 7516);
        Check(start with { Thunder = 7525, Aero = 7526, Black = 10 }, 7507);
        Check(ready with { Jolt = 16530, InRange = true, Contre = false, Fleche = false }, 7503, 0);
        Check(start with { Pull = true, Combat = false, Weave = false }, 7505, 0);
        Check(start.Preview(25855), 7507);
        Check(start.Preview(37004), 7505);
        Check(start.Preview(7511), 7505);
        Check(start with { Level = 1 }, 7504, 0);
        Check(start with { Level = 2, Instant = true }, 7503, 0);
        Check(start with { Level = 34, Black = 20, White = 20, InRange = true }, 7504, 0);
        Check(start with { Level = 35, Black = 20, White = 20, InRange = true }, 7503, 0);
        Check(start with { Level = 35, Black = 35, White = 35, InRange = true }, 7504, 0);
        var pair = start with { EmboldenIn = 0, ManaficationIn = 0, Combat = true, Weave = true, Black = 6, White = 6, Swift = true, InRange = true };
        Check(pair, 7503, 7561);
        Check(pair with { Instant = true, Swift = false }, 7505);
        var burst = pair with { Black = 12, Swift = false, Fleche = false };
        Check(burst, 7503, 7520);
        Check(burst with { Buffed = true, Vice = 25 }, 7503, 7521);
        Check(burst with { Buffed = true, Vice = 25, Swordplay = true }, 7504, 37005);
        Check(burst with { Buffed = true, Combo = 45960 }, 7512, 7519);
        Check(burst with { Buffed = true, Combo = 45961 }, 7516, 7519);
        Check(burst with { Buffed = true, Prefulgence = 8 }, 7503, 37007);
        Check(ready with { Combat = true, InRange = true, EmboldenIn = 8 }, 7503);
        Check(ready with { Combat = true, InRange = true, EmboldenIn = 8, Black = 90 }, 7504);
        Check(start with { Fire = true, Stone = true, FireTime = 15, StoneTime = 3 }, 7511);
        Check(start with { Accelerated = true, Fire = true }, 7507);
        Check(start with { Jolt = 37006, GrandTime = 2, Instant = true }, 7503);
        Check(burst with { EmboldenIn = 30, ManaficationIn = 25, Contre = false, Charges = 2 }, 7503, 7518);
        var group = start with { Aoe = true };
        Check(group with { Level = 14 }, 7503, 0);
        Check(group with { Level = 15 }, 7503, 0);
        Check(group with { Level = 15, Instant = true }, 7509, 0);
        Check(group with { Level = 18, Black = 7 }, 16524, 0);
        Check(group with { Level = 22, Black = 7 }, 16525, 0);
        Check(group with { Pull = true, Combat = false, Weave = false }, 16524, 0);
        Check(group.Preview(16524), 7509, 7519);
        Check(group.Preview(16525), 7509, 7519);
        Check(group with { Accelerated = true }, 7509, 7519);
        Check(group with { Jolt = 37006 }, 7509, 7519);
        var full = group with { Black = 50, White = 50 };
        Check(full with { Level = 51 }, 16524);
        Check(full with { Level = 52 }, 16524, 7517, 7513);
        Check(full with { MoulinetRange = true }, 7513, 7519);
        Check(group with { Swordplay = true, MoulinetRange = true }, 7513, 7519);
        Check(group with { Combo = 7530, MoulinetRange = true }, 7513, 7519);
        Check(group with { Combo = 37002, MoulinetRange = true, Aoe = false }, 7513);
        Check(group with { Combo = 7527, InRange = true }, 7512, 7519);
        Check(group with { Thunder = 7525, Aero = 7526, Black = 9 }, 16525, 7519);
        Check(group with { Thunder = 7525, Level = 68 }, 16524, 7519);
        Check(group with { Jolt = 16530 }, 7509, 7519);
        Check(group with { Jolt = 25858 }, 7509, 7519);
        if (Rotation.Button(16526) != 7509 || Rotation.Button(37003) != 7513) throw new Exception("AoE aliases");
        Console.WriteLine("54 rotation scenarios and AoE aliases passed");
        var defaults = new Configuration();
        if (defaults.Aoe || JsonConvert.DeserializeObject<Configuration>("{\"Enabled\":true}")!.Aoe || !defaults.Enabled || defaults.Primary != Configuration.DefaultPrimary || defaults.Secondary != Configuration.DefaultSecondary || defaults.Melee != Configuration.DefaultMelee) throw new Exception("Incorrect defaults");
        var config = new Configuration { Aoe = true, Enabled = false, Primary = new Vector4(.1f, .2f, .3f, 1), Secondary = new Vector4(.4f, .5f, .6f, 1), Melee = new Vector4(.7f, .8f, .9f, 1) };
        var restored = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(config)) ?? throw new Exception("Missing config");
        if (!restored.Aoe || restored.Enabled != config.Enabled || restored.Primary != config.Primary || restored.Secondary != config.Secondary || restored.Melee != config.Melee || restored.Version != config.Version) throw new Exception("Settings round trip failed");
        Console.WriteLine("Defaults and JSON round trip passed");
    }
}
