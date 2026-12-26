using System;
using System.Numerics;
using HaniRotation;
using Newtonsoft.Json;

namespace Dalamud.Configuration { public interface IPluginConfiguration { int Version { get; set; } } }

internal static class Program
{
    private static void Main()
    {
        var defaults = new Configuration();
        if (!defaults.Enabled || defaults.Primary != Configuration.DefaultPrimary || defaults.Secondary != Configuration.DefaultSecondary || defaults.Melee != Configuration.DefaultMelee) throw new Exception("Incorrect defaults");
        var config = new Configuration { Enabled = false, Primary = new Vector4(.1f, .2f, .3f, 1), Secondary = new Vector4(.4f, .5f, .6f, 1), Melee = new Vector4(.7f, .8f, .9f, 1) };
        var restored = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(config)) ?? throw new Exception("Missing config");
        if (restored.Enabled != config.Enabled || restored.Primary != config.Primary || restored.Secondary != config.Secondary || restored.Melee != config.Melee || restored.Version != config.Version) throw new Exception("Settings round trip failed");
        Console.WriteLine("Defaults and JSON round trip passed");
    }
}
