using System;
using HaniRotation;

internal static class RangedChecks
{
    internal static void Run()
    {
        int count = 0;
        void Expect(Guidance actual, uint primary, uint secondary = 0)
        {
            count++;
            if (actual != new Guidance(primary, secondary, 0))
                throw new Exception($"Ranged case {count}: expected {primary}/{secondary}, got {actual}");
        }
        foreach (var (id, probe, name) in new (uint, uint, string)[] {
            (38,15989,"Dancer"), (23,97,"Bard"), (31,2866,"Machinist"), (35,7503,"Red Mage"),
            (36,0,"No supported job active"), (38,15989,"Dancer") })
            if (Jobs.Probe((JobId)id) != probe || Jobs.Name((JobId)id) != name)
                throw new Exception($"Wrong detection for {id}");
        foreach (var (id, button) in new (uint, uint)[] {
            (16192,15997), (16196,15998), (25790,15998), (36985,16005), (16495,97),
            (16494,36974), (7406,100), (25784,16496), (7411,2866), (7412,2868),
            (16501,2864), (36978,7410), (36981,25788), (36980,2890) })
            if (Jobs.Button(id) != button) throw new Exception($"Bad alias for {id}");

        var d = new Dancer(100, false, 15989, 0, 0);
        Expect(d.Decide(), 15990);
        Expect((d with { Level = 1, Aoe = true }).Decide(), 15989);
        Expect((d with { Level = 15, Aoe = true }).Decide(), 15993);
        Expect((d with { Aoe = true, Combo = 15993 }).Decide(), 15994);
        Expect((d with { StandardReady = true }).Decide(), 15997);
        Expect((d with { TechnicalReady = true, StandardReady = true }).Decide(), 15998);
        foreach (uint step in new uint[] {15999,16000,16001,16002})
            Expect((d with { Dancing = true, Step = step, Fan3 = true }).Decide(), step);
        Expect((d with { Dancing = true }).Decide(), 15997);
        Expect((d with { Dancing = true, Technical = true }).Decide(), 15998);
        Expect((d with { Flow = true, Fan3 = true }).Decide(), 15992, 16009);
        Expect((d with { Symmetry = true, Aoe = true, Fan = true, Feathers = 2 }).Decide(), 15995, 16008);
        Expect((d with { Dawn = true, Esprit = 50 }).Decide(), 16005);
        Expect((d with { LastDance = true }).Decide(), 36983);

        var b = new Bard(100, false, 20, 20, 0);
        Expect((b with { Level = 1, Aoe = true, Venom = 0, Wind = 0 }).Decide(), 97);
        Expect((b with { Wind = 0, Venom = 0 }).Decide(), 113);
        Expect((b with { Venom = 0 }).Decide(), 100);
        Expect((b with { Venom = 3 }).Decide(), 3560);
        Expect((b with { Level = 55, Venom = 3 }).Decide(), 100);
        Expect((b with { Aoe = true, Wind = 0, Bloodletter = true }).Decide(), 106, 117);
        Expect((b with { Proc = true, Aoe = true }).Decide(), 36974);
        Expect((b with { Proc = true, Barrage = true }).Decide(), 98);
        Expect((b with { SongEnding = true, Minuet = true, Ballad = true }).Decide(), 97, 3559);
        Expect((b with { SongEnding = true, Ballad = true }).Decide(), 97, 114);
        Expect((b with { SongEnding = true, Paeon = true }).Decide(), 97, 116);
        Expect((b with { Pitch = true, Voice = 80 }).Decide(), 16496, 7404);
        Expect((b with { Blast = true }).Decide(), 16496);
        Expect((b with { Encore = true }).Decide(), 36977);

        var m = new Machinist(100, false, 0, 0, 0);
        Expect((m with { Level = 1, Combo = 2866, Aoe = true }).Decide(), 2866);
        Expect((m with { Combo = Jobs.Button(7411) }).Decide(), 2868);
        Expect((m with { Combo = Jobs.Button(7412) }).Decide(), 2873);
        Expect((m with { Aoe = true, Combo = 2866 }).Decide(), 2870);
        Expect((m with { Drill = true, Reassemble = true }).Decide(), 16498, 2876);
        Expect((m with { Drill = true, Aoe = true, Reassemble = true }).Decide(), 16499);
        Expect((m with { Anchor = true, Battery = 50, Robot = true }).Decide(), 2872, 2864);
        Expect((m with { Heat = 50, Wildfire = true, Hypercharge = true }).Decide(), 2866, 2878);
        Expect((m with { FreeHeat = true, Hypercharge = true }).Decide(), 2866, 17209);
        Expect((m with { Overheated = true, Drill = true, Gauss = true }).Decide(), 7410, 2874);
        Expect((m with { Overheated = true, Aoe = true, Ricochet = true }).Decide(), 16497, 2890);
        Expect((m with { Excavator = true }).Decide(), 25788);
        Expect((m with { FullMetal = true }).Decide(), 36982);
        foreach (bool group in new[] { false, true })
        {
            var dance = new Dancer(100, group, 0, 0, 0) { Tillana = true, TechnicalReady = true, Fan3 = true };
            var saw = m with { Aoe = group, Excavator = true, Saw = true, Reassemble = true, Gauss = true };
            for (int frame = 0; frame < 2; frame++)
            {
                var firstDance = dance.Decide();
                var firstSaw = saw.Decide();
                Expect(firstDance, 15998, 16009);
                Expect(firstSaw, 25788, 2876);
                Expect(dance.Decide(firstDance.RetryWithoutTool(Availability.Blocked)), group ? 15993u : 15989u, 16009);
                Expect(saw.Decide(firstSaw.RetryWithoutTool(Availability.Blocked)), group ? 2870u : 2866u, 2874);
            }
            Expect(dance.Decide(dance.Decide().RetryWithoutTool(Availability.Ready)), 15998, 16009);
            Expect(saw.Decide(saw.Decide().RetryWithoutTool(Availability.Ready)), 25788, 2876);
            Expect((dance with { Dancing = true, Technical = true }).Decide(true), 15998);
            Expect((dance with { Dancing = true, Step = 15999 }).Decide(true), 15999);
            Expect((dance with { Improvising = true }).Decide(true), 0);
            Expect((saw with { Anchor = true }).Decide(true), 2872, 2876);
            Expect((saw with { FullMetal = true }).Decide(true), 36982, 2874);
            Expect((saw with { Overheated = true }).Decide(), group ? 16497u : 7410u, 2874);
        }
        Console.WriteLine($"{count} physical ranged scenarios, detection and aliases passed");
    }
}
