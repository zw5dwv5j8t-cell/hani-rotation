using System;
using HaniRotation;

internal static class TankChecks
{
    internal static void Run()
    {
        int count = 0;
        void Check(Guidance actual, uint primary, uint ability = 0)
        {
            count++;
            if (actual != new Guidance(primary, ability, 0))
                throw new Exception($"Tank case {count}: expected {primary}/{ability}, got {actual}");
        }
        foreach (var (id, probe, name) in new (uint,uint,string)[] {
            (19,9,"Paladin"), (21,31,"Warrior"), (32,3617,"Dark Knight"), (37,16137,"Gunbreaker"),
            (36,0,"No supported job active"), (19,9,"Paladin") })
            if (Jobs.Probe((JobId)id) != probe || Jobs.Name((JobId)id) != name)
                throw new Exception($"Detection {id}");
        foreach (var (id, button) in new (uint,uint)[] {
            (3539,21),(36922,7383),(36919,16460),(25750,16459),(16465,49),(16463,51),
            (36924,38),(36925,25753),(16470,16467),(7390,3625),(36930,7392),(36931,7391),
            (16150,16146),(36939,36937),(16165,16144),(25759,16155),(36936,16155) })
            if (Jobs.Button(id) != button) throw new Exception($"Button {id}");

        var t = new Tank(100,false,0);
        var a = t with { Aoe=true };
        var low = new Tank(1,true,0);
        Check(low.Paladin(10000,false,false,false,false,0),9);
        Check((t with {Combo=9}).Paladin(0,false,false,false,false,20),15,20);
        Check((t with {Combo=15}).Paladin(0,false,false,false,false,0),21);
        Check((a with {Combo=7381,Level=39}).Paladin(0,false,false,false,false,0),7381);
        Check((a with {Combo=7381}).Paladin(0,false,false,false,false,0),16457);
        Check(t.Paladin(1000,true,true,true,true,0),16459);
        Check(t.Paladin(999,true,true,true,true,0),3538);
        Check(t.Paladin(999,false,false,true,true,0),16460);
        Check(t.Paladin(1000,false,false,true,true,0),7384);
        Check(a.Paladin(1000,false,false,true,true,0),16458);
        Check(low.Warrior(0,0,false,false,false,0),31);
        Check((t with {Combo=31}).Warrior(0,0,false,false,false,0),37);
        Check((t with {Combo=37}).Warrior(0,10,false,false,false,0),45);
        Check((t with {Combo=37}).Warrior(0,11,false,false,false,0),42);
        Check((a with {Combo=41}).Warrior(0,0,false,false,false,0),16462);
        Check(t.Warrior(50,20,false,false,false,38),49,38);
        Check(a.Warrior(0,20,true,false,false,0),51);
        Check((t with {Level=79}).Warrior(50,20,false,true,false,0),51);
        Check(t.Warrior(50,20,false,true,false,0),49);
        Check(t.Warrior(50,20,true,false,true,0),25753);
        Check(low.DarkKnight(0,false,false,0),3617);
        Check((t with {Combo=3617}).DarkKnight(0,false,false,0),3623);
        Check((t with {Combo=3623}).DarkKnight(49,false,false,0),3632);
        Check(a.DarkKnight(0,false,false,0),3621);
        Check((a with {Combo=3621}).DarkKnight(0,false,false,0),16468);
        Check(t.DarkKnight(50,false,false,3625),7392,3625);
        Check(a.DarkKnight(0,true,false,0),7391);
        Check(t.DarkKnight(0,true,true,0),36932);
        if (low.Darkness(10000,false)!=0 || t.Darkness(5999,false)!=0 || t.Darkness(6000,false)!=16467 ||
            a.Darkness(0,true)!=16466 || (t with {Level=35}).Darkness(3000,false)!=16466 ||
            (t with {Level=69}).Darkness(3000,false)!=16467) throw new Exception("Dark Knight reserve");
        if (Tank.ZoneAction(79) != 16144 || Tank.ZoneAction(80) != 16165 ||
            Jobs.Button(Tank.ZoneAction(100)) != Jobs.Button(16144))
            throw new Exception("Zone upgrade or hotbar identity");
        Check(t.Gunbreaker(0,0,false,false,false,false,16144).Filter(
            Availability.Ready, Availability.Ready, Availability.Blocked),16137,16144);
        foreach (var mode in new[] { t, a })
        foreach (var (zone, bow, expected) in new (bool,bool,uint)[] {
            (true,true,mode.Aoe ? 16159u : 16144u), (true,false,16144), (false,true,16159), (false,false,0) })
            Check(mode.Gunbreaker(0,0,false,false,false,false,mode.ZoneOrBowShock(zone,bow)),
                mode.Aoe ? 16141u : 16137u, expected);
        Check(low.Gunbreaker(0,0,false,false,false,false,0),16137);
        Check((t with {Combo=16137}).Gunbreaker(0,0,false,false,false,false,0),16139);
        Check((t with {Combo=16139}).Gunbreaker(1,0,false,false,true,true,0),16145);
        Check((a with {Combo=16141}).Gunbreaker(0,0,false,false,false,false,0),16149);
        Check(a.Gunbreaker(1,0,false,false,true,false,0),16163);
        Check(t.Gunbreaker(1,0,false,false,false,false,0),16162);
        Check(t.Gunbreaker(1,0,false,false,true,false,0),16146);
        Check(a.Gunbreaker(0,16147,true,true,false,false,16155),16146,16155);
        Check(t.Gunbreaker(2,0,false,false,true,true,0),25760);
        Check(t.Gunbreaker(0,0,false,true,false,false,0),16153);
        Check(t.Gunbreaker(0,0,true,false,false,false,0),36937);
        Check(t.Gunbreaker(0,36939,false,false,false,false,0),36937);
        foreach (bool group in new[] { false, true })
        foreach (bool spirits in new[] { false, true })
        foreach (bool circle in new[] { false, true })
        {
            var paladin = new Tank(100, group, 0);
            uint expected = group && circle ? 23u : spirits ? 29u : circle ? 23u : 0;
            Check(paladin.Paladin(0, false, false, false, false, paladin.SpiritsOrCircle(spirits, circle)),
                group ? 7381u : 9u, expected);
        }
        Console.WriteLine($"{count} tank scenarios, MP reserve, detection and button aliases passed.");
    }
}
