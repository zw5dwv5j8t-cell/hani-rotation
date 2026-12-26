using System;
using System.Numerics;
using HaniRotation;
using Newtonsoft.Json;

namespace Dalamud.Configuration { public interface IPluginConfiguration { int Version { get; set; } } }

internal static class Program
{
    private static void Main()
    {
        var start = new Rotation(100, 0, 0, false, false, false, false, false, 0, 37004, 25855, 25856, true, true);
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
        Console.WriteLine("10 rotation scenarios passed");
        var defaults = new Configuration();
        if (!defaults.Enabled || defaults.Primary != Configuration.DefaultPrimary || defaults.Secondary != Configuration.DefaultSecondary || defaults.Melee != Configuration.DefaultMelee) throw new Exception("Incorrect defaults");
        var config = new Configuration { Enabled = false, Primary = new Vector4(.1f, .2f, .3f, 1), Secondary = new Vector4(.4f, .5f, .6f, 1), Melee = new Vector4(.7f, .8f, .9f, 1) };
        var restored = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(config)) ?? throw new Exception("Missing config");
        if (restored.Enabled != config.Enabled || restored.Primary != config.Primary || restored.Secondary != config.Secondary || restored.Melee != config.Melee || restored.Version != config.Version) throw new Exception("Settings round trip failed");
        Console.WriteLine("Defaults and JSON round trip passed");
    }
}
