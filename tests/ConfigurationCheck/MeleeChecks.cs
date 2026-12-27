using System;
using HaniRotation;

internal static class MeleeChecks
{
    internal static void Run()
    {
        int count = 0;
        void Check(Guidance actual, uint primary, uint ability = 0)
        {
            count++;
            if (actual != new Guidance(primary, ability, 0))
                throw new Exception($"Melee case {count}: expected {primary}/{ability}, got {actual}");
        }
        foreach (var (id, probe, name) in new (uint, uint, string)[] {
            (20,53,"Monk"), (22,75,"Dragoon"), (30,2240,"Ninja"), (34,7477,"Samurai"),
            (39,24373,"Reaper"), (41,34606,"Viper"), (36,0,"No supported job active"), (20,53,"Monk") })
            if (Jobs.Probe((JobId)id) != probe || Jobs.Name((JobId)id) != name)
                throw new Exception($"Detection {id}");
        foreach (var (id, button) in new (uint, uint)[] {
            (36945,53),(36948,25764),(36954,78),(25772,88),(36957,2248),(36960,7402),
            (36963,7477),(36966,7867),(36970,24382),(24397,24384),(34612,34606),(34619,34615),(34643,35920) })
            if (Jobs.Button(id) != button) throw new Exception($"Button {id}");

        var m = new Melee(100,false,0);
        var a = m with { Aoe = true };
        var low = new Melee(1,true,0);
        Check(low.Monk(false,false,0,0,0,false,0),53);
        Check(m.Monk(false,false,0,0,0,false,36940),74,36940);
        Check(m.Monk(true,false,0,1,0,false,0),54);
        Check(m.Monk(false,true,0,0,0,false,0),66);
        Check(a.Monk(false,false,0,0,0,false,0),62);
        Check(a.Monk(true,false,0,0,0,false,0),16473);
        Check(a.Monk(false,true,0,0,0,false,0),70);
        Check(a.Monk(false,true,0,0,0,true,0),25764);
        Check(low.Dragoon(0,0,0),75);
        Check((m with {Combo=75}).Dragoon(20,0,0),87);
        Check((m with {Combo=75}).Dragoon(20,20,85),78,85);
        Check((m with {Combo=87}).Dragoon(20,0,0),88);
        Check((m with {Combo=88}).Dragoon(20,20,0),3556);
        Check((m with {Combo=3554}).Dragoon(20,20,0),36952);
        Check((a with {Combo=86}).Dragoon(0,0,0),7397);
        Check((a with {Combo=7397}).Dragoon(0,0,0),16477);
        Check(low.Ninja(0,false,false,false,0),2240);
        Check((m with {Combo=2242}).Ninja(0,false,false,false,0),3563);
        Check((m with {Combo=2242}).Ninja(1,false,false,false,0),2255);
        Check(m.Ninja(0,true,true,true,2248),0);
        Check(m.Ninja(0,false,true,false,0),25778);
        Check((a with {Combo=2254}).Ninja(0,false,false,false,7401),16488,7401);
        Check(low.Samurai(false,false,false,false,0,false,0),7477);
        Check(m.Samurai(true,false,false,false,0,false,0),7867);
        Check((m with {Combo=7477}).Samurai(true,false,false,false,40,false,0),7479);
        Check((m with {Combo=7477}).Samurai(true,true,false,false,40,false,0),7480);
        Check(m.Samurai(true,true,true,false,40,false,0),7867);
        Check(m.Samurai(false,false,false,false,40,true,0),16483);
        Check(a.Samurai(true,true,false,false,40,false,0),7867);
        Check(a.Samurai(true,false,false,true,40,false,0),7485);
        Check(low.Reaper(0,false,false,0,false,false,false,0),24373);
        Check(a.Reaper(0,false,false,0,false,false,false,0),24379);
        Check(m.Reaper(0,true,true,0,false,false,false,0),24383);
        Check(m.Reaper(30,false,false,2,true,false,false,24389),24383,24389);
        Check(a.Reaper(30,false,false,1,false,false,false,0),24398);
        Check(a.Reaper(30,false,false,0,false,true,false,0),24381);
        Check((m with {Combo=24374}).Reaper(30,false,false,0,false,false,false,0),24375);
        Check(low.Viper(34606,true,false,false,0,false,false,0),34606);
        Check(m.Viper(34608,false,true,false,0,false,false,0),34607);
        Check(a.Viper(34618,false,false,true,0,false,false,35920),34615,35920);
        Check(a.Viper(34614,false,false,false,0,false,false,0,0,true),34623);
        Check(m.Viper(34606,false,false,false,0,false,false,0,2),34622);
        Check(a.Viper(34614,false,false,false,0,false,false,0,5),34625);
        Check(m.Viper(34606,false,false,false,0,true,false,0),34626);
        Check((m with {Level=90}).Viper(0,false,false,false,4,false,false,0),34627);
        for (int i=0;i<4;i++) Check(m.Viper(0,false,false,false,5-i,false,false,0),34627u+(uint)i);
        Check(m.Viper(0,false,false,false,1,false,false,0),34626);
        Check(new Guidance(m.ViperFallback(34608,false,true,false,0,0),35920,0),34607,35920);
        Check(new Guidance(a.ViperFallback(34618,false,false,true,0,0),0,0),34615);
        Check(new Guidance(m.ViperFallback(34606,true,false,false,4,0),0,0),0);
        Check(new Guidance(a.ViperFallback(34614,false,false,false,0,5),0,0),0);
        Console.WriteLine($"{count} melee scenarios, detection and button aliases passed.");
    }
}
