using HaniRotation;
using System;
using Newtonsoft.Json;

internal static class MitigationChecks
{
    public static void Run()
    {
        var c = new Configuration();
        if (Mitigation.Window(1025, 3, c)) throw new Exception("Opt in");
        c.MitigationEnabled = true;
        if (!Mitigation.Window(1025, 4, c) || !Mitigation.Window(48920, 1, c) ||
            Mitigation.Window(1025, 4.1f, c) || Mitigation.Window(1025, 0, c) ||
            Mitigation.Window(48921, 2, c)) throw new Exception("Cast window");
        void Check(JobId job, uint expected, uint status = 0, float left = 4, bool primed = false, uint blocked = 0)
        {
            uint result = Mitigation.Pick(job, left, c, id => id != blocked && !(primed && id == 24298),
                id => status == id, id => status == id, primed);
            if (expected != result) throw new Exception($"{job}: {result} expected {expected}");
        }
        foreach (var job in new[]{JobId.Reaper, JobId.Viper, JobId.Monk, JobId.Dragoon, JobId.Ninja, JobId.Samurai})
        { Check(job, 7549); Check(job, 0, 1195); }
        foreach (var job in new[]{JobId.BlackMage, JobId.Summoner, JobId.RedMage, JobId.Pictomancer})
        { Check(job, 7560); Check(job, 0, 1203); }
        foreach (var job in new[]{JobId.Gunbreaker, JobId.Paladin, JobId.DarkKnight, JobId.Warrior})
        { Check(job, 7535); Check(job, 0, 1193); }
        Check(JobId.Bard, 7405); Check(JobId.Dancer, 16012); Check(JobId.Machinist, 16889);
        Check(JobId.Bard, 0, 1826); Check(JobId.WhiteMage, 16536); Check(JobId.WhiteMage, 37011, 3881);
        Check(JobId.Scholar, 188); Check(JobId.Scholar, 186, blocked: 188);
        Check(JobId.Scholar, 0, 2609, blocked: 188); Check(JobId.Scholar, 0, left: 1, blocked: 188);
        Check(JobId.Astrologian, 3613); Check(JobId.Astrologian, 37031, 3895);
        Check(JobId.Astrologian, 16559, blocked: 3613); Check(JobId.Astrologian, 3601, 1892);
        Check(JobId.Sage, 24298); Check(JobId.Sage, 24310, blocked: 24298);
        Check(JobId.Sage, 24286, primed: true, blocked: 24310);
        if (Mitigation.Pick(JobId.Sage, 4, c, id => id == 24290, _ => false, _ => false, false) != 24290)
            throw new Exception("Eukrasia setup");
        c.SkipCovered = c.ExtraGlow = c.PreShield = false;
        c.WarningSeconds = 12;
        c.MitigationColor = new(.1f, .2f, .3f, 1);
        c = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(c));
        Check(JobId.Viper, 7549, 1195); Check(JobId.Scholar, 0, blocked: 188);
        if (c.ExtraGlow || c.WarningSeconds != 10 || c.MitigationColor.X != .1f) throw new Exception("Mitigation settings");
        Console.WriteLine("Mitigation checks passed for all 21 jobs, timing, duplicate suppression and settings.");
    }
}
