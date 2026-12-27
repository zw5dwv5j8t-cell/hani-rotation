using System;
using HaniRotation;

internal static class HealerChecks
{
    internal static void Run()
    {
        int count = 0;
        void Check(Guidance actual, uint primary, uint ability = 0)
        {
            count++;
            if (actual != new Guidance(primary, ability, 0))
                throw new Exception($"Healer case {count}: expected {primary}/{ability}, got {actual}");
        }
        foreach (var (id, name, probe, dot) in new (uint,string,uint,uint)[] {
            (24,"White Mage",119,1871), (28,"Scholar",17869,1895),
            (33,"Astrologian",3596,1881), (40,"Sage",24283,2616) })
        {
            var job = (JobId)id;
            if (Jobs.Name(job) != name || Jobs.Probe(job) != probe ||
                !Healer.IsDot(job,dot,1,1) || Healer.IsDot(job,dot,2,1) || Healer.IsDot(job,999,1,1))
                throw new Exception(name);
        }
        foreach (var (id, key) in new (uint,uint)[] {
            (25859,119),(16532,121),(25860,139),(25865,17869),(16540,17864),(25866,16539),
            (25871,3596),(16554,3599),(25872,3615),(7444,37022),(24314,24283),(37032,24297),
            (24313,24289),(24316,24304) })
            if (Jobs.Button(id) != key) throw new Exception($"Healer button {id}");

        var low = new Healer(1,true,0);
        var due = new Healer(100,false,3);
        var active = new Healer(100,false,4,7562);
        var pack = new Healer(100,true,0);
        Check(low.WhiteMage(true,true,true,true),119);
        Check(due.WhiteMage(false,false,true,true),121,136);
        Check(active.WhiteMage(false,false,false,false),119,7562);
        Check(pack.WhiteMage(false,false,false,true),139,3571);
        Check(pack.WhiteMage(false,true,false,false),37009);
        Check(pack.WhiteMage(true,true,false,false),16535);
        Check(low.Scholar(true,true,true),17869);
        Check(due.Scholar(false,false,true),17864,166);
        Check(active.Scholar(false,true,true),17869,7436);
        Check(pack.Scholar(true,true,true),16539,37012);
        Check(low.Astrologian(true,true,true),3596);
        Check(due.Astrologian(false,true,true),3599,16552);
        Check(active.Astrologian(false,false,true),3596,37022);
        Check(pack.Astrologian(true,true,true),3615,37029);
        Check(low.Sage(false,true,true,true),24283);
        Check(due.Sage(false,true,true,false),24290);
        Check(due.Sage(true,true,true,false),24283);
        Check(active.Sage(true,false,false,false),0);
        Check(active.Sage(false,true,false,true),24289,37033);
        Check(active.Sage(false,false,false,false),24283,7562);
        Check((pack with { Level = 46 }).Sage(false,false,true,false),24297);
        Check((pack with { Level = 81 }).Sage(false,false,true,false),24304);
        Check(pack.Sage(false,false,false,false),24290);
        Check(pack.Sage(true,false,false,false),24297);
        foreach (bool group in new[] { false, true })
        foreach (float distance in new[] { 20f, 21f })
        {
            var ranged = new Healer(100, group, 10, 7562, distance);
            Check(ranged.WhiteMage(false, false, false, true), group ? 139u : 119u, distance <= 20 ? 3571u : 7562u);
            Check(ranged.Astrologian(false, false, true), group ? 3615u : 3596u, distance <= 20 ? 37022u : 7562u);
        }
        Console.WriteLine($"{count} healer scenarios, detection, effect ownership and button aliases passed.");
    }
}
