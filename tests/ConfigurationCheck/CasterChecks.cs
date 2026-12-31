using System;
using HaniRotation;

internal static class CasterChecks
{
    internal static void Run()
    {
        int count = 0;
        void Expect(Guidance actual, uint primary, uint secondary = 0)
        {
            count++;
            if (actual != new Guidance(primary, secondary, 0))
                throw new Exception($"Caster case {count}: expected {primary}/{secondary}, got {actual}");
        }
        CastLookahead Cast(uint id, float elapsed = .75f, bool same = true, bool active = true) =>
            CastLookahead.Read(active, id, elapsed, 1.5f, same);
        foreach (var job in new[] { JobId.WhiteMage, JobId.Scholar, JobId.Astrologian, JobId.Sage })
            if (new NextGlobal(.75f).DotAtNext(job, Cast(Jobs.Probe(job)), 3.75f) != 3)
                throw new Exception($"Missing mid-cast refresh for {job}");
        Guidance Glare(CastLookahead cast) =>
            new Healer(100, false, NextGlobal.Read(57, 0, 0, true, cast).DotAtNext(JobId.WhiteMage, cast, 3.6f)).WhiteMage(false,false,false,false);
        Expect(Glare(Cast(25859)), 121);
        Expect(Glare(Cast(25859, .74f)), 119);
        Expect(Glare(Cast(25859, same:false)), 119);
        Expect(Glare(Cast(25859, active:false)), 119);
        Expect(Glare(Cast(25859, float.NaN)), 119);
        Expect(Glare(Cast(120)), 119);
        Expect(new BlackMage(100,false,10000,false,true,Cast(3576).HeartsAtCompletion(100,0)).Decide(),152);
        Expect(new BlackMage(100,true,10000,false,true,Cast(159).HeartsAtCompletion(100,0)).Decide(),147);
        Expect(new Summoner(100,false) { Pet = Cast(25798,same:false).PetAtCompletion(false) }.Decide(),163);
        var canvas = new Pictomancer(100,false);
        Expect(Cast(34664,same:false).After(canvas).Decide(),34690);
        Expect(Cast(34668,same:false).After(canvas with { Creature=true }).Decide(),34691);
        Expect(Cast(34669,same:false).After(canvas with { Creature=true, Weapon=true }).Decide(),34650);
        foreach (var (id, probe) in new (uint, uint)[] { (35,7503), (25,142), (27,163), (42,34650), (36,0), (0,0), (35,7503) })
            if (Jobs.Probe((JobId)id) != probe) throw new Exception($"Wrong target check for {id}");
        foreach (var (upgrade, button) in new (uint, uint)[] { (36987,7447), (25794,147), (36992,25800),
            (25840,25804), (25834,25884), (36994,163), (25885,25822), (34661,34659),
            (34680,34678), (34673,35347), (34663,34663), (37004,7503) })
            if (Jobs.Button(upgrade) != button) throw new Exception($"Bad button for {upgrade}");

        var fire = new BlackMage(100, false, 10000, true, false, 3);
        Expect(fire.Decide(), 3577);
        Expect((fire with { Level = 1, Aoe = true }).Decide(), 142);
        Expect((fire with { Level = 25, Hearts = 0, Mp = 800, TransposeReady = true }).Decide(), 0, 149);
        Expect((fire with { Level = 35, Mp = 0, Hearts = 0 }).Decide(), 154);
        Expect((fire with { Thunder = true, Aoe = true }).Decide(), 7447);
        Expect((fire with { Paradox = true }).Decide(), 141);
        Expect((fire with { Aoe = true }).Decide(), 162);
        Expect((fire with { Star = true, Mp = 0 }).Decide(), 36989);
        Expect((fire with { Mp = 800, Hearts = 0 }).Decide(), 16505);
        Expect((fire with { Mp = 0, Manafont = true }).Decide(), 0, 158);
        var ice = fire with { Fire = false, Ice = true, Hearts = 0, Mp = 0 };
        Expect(ice.Decide(), 3576);
        Expect((ice with { Aoe = true }).Decide(), 159);
        Expect((ice with { Hearts = 3, Mp = 10000 }).Decide(), 152);
        Expect((ice with { Polyglot = true }).Decide(), 16507);

        var smn = new Summoner(100, false) { Pet = true, Ruby = true };
        Expect((smn with { Level = 1, Pet = false }).Decide(), 163);
        Expect((smn with { Pet = false }).Decide(), 25798);
        Expect((smn with { Charge = true }).Decide(), 25800);
        Expect((smn with { Trance = true, Enkindle = true }).Decide(), 163, 7429);
        Expect((smn with { Trance = true, Aoe = true, Flash = true }).Decide(), 16511, 36991);
        Expect(smn.Decide(), 25802);
        Expect((smn with { Topaz = true, Drain = true }).Decide(), 25803, 16508);
        Expect((smn with { Emerald = true, Aoe = true, Drain = true }).Decide(), 25804, 16510);
        Expect((smn with { Attuned = true, Level = 25, Aoe = true }).Decide(), 25883);
        Expect((smn with { Attuned = true, Aoe = true, Stacks = true, Spend = true }).Decide(), 25884, 3578);
        Expect((smn with { FlowSpell = true, Attuned = true }).Decide(), 25822);
        Expect((smn with { Ruby = false, Further = true }).Decide(), 7426);

        var pct = new Pictomancer(100, false);
        Expect((pct with { Level = 24, Aoe = true }).Decide(), 34650);
        Expect((pct with { Level = 25, Aoe = true }).Decide(), 34656);
        Expect(pct.Decide(), 34689);
        pct = pct with { Creature = true };
        Expect(pct.Decide(), 34690);
        pct = pct with { Weapon = true };
        Expect(pct.Decide(), 34691);
        pct = pct with { Landscape = true };
        Expect((pct with { Scenic = true }).Decide(), 34650, 35349);
        Expect((pct with { Living = true }).Decide(), 34650, 35347);
        Expect((pct with { Hammer = true }).Decide(), 34678);
        Expect((pct with { Palette = true }).Decide(), 34650, 34683);
        Expect((pct with { Subtractive = true, Aoe = true }).Decide(), 34659);
        Expect((pct with { BlackPaint = true }).Decide(), 34663);
        Expect((pct with { Rainbow = true }).Decide(), 34688);
        Expect((pct with { Prism = true }).Decide(), 34681);
        foreach (bool group in new[] { false, true })
        {
            var lines = new BlackMage(52, group, 10000, true, false, 0) { LeyLines = true };
            Expect(lines.Decide(), group ? 162u : 141u, 3573);
            Expect((lines with { Level = 51 }).Decide(), group ? 162u : 141u);
            Expect((lines with { Level = 100, Amplifier = true }).Decide(), group ? 162u : 3577u, 3573);
            Expect((lines with { Level = 100, LeyLines = false, Amplifier = true }).Decide(), group ? 162u : 3577u, 25796);
            Expect((lines with { Mp = 0, Manafont = true }).Decide(), 0, 158);
        }
        var movement = new MotifMovement();
        var origin = System.Numerics.Vector3.Zero;
        if (movement.Stationary(origin, 0) || movement.Stationary(origin, 16) ||
            !movement.Stationary(origin, 100) || movement.Stationary(origin, 700) ||
            movement.Stationary(origin + System.Numerics.Vector3.UnitX, 800) ||
            movement.Stationary(null, 900) || movement.Stationary(origin, 1000))
            throw new Exception("Stale or moving position accepted for a motif");
        var holy = new ActionCheck(34662, 34662, Availability.Blocked);
        static ActionCheck Motif(uint button) => new(button, button switch
        {
            34689 => 34664u, 34690 => 34668u, 34691 => 34669u, _ => throw new Exception("Unexpected motif")
        }, Availability.Ready);
        static ActionCheck NoProbe(uint _) => throw new Exception("Unexpected fallback");
        foreach (bool group in new[] { false, true })
        {
            foreach (int level in new[] { 80, 89, 90, 100 })
            {
                var paint = new Pictomancer(level, group) { Paint = Pictomancer.UseWhitePaint(level, 5), Portrait = true };
                Expect(paint.Decide(), 34662, 34676);
                Expect((paint with { Paint = Pictomancer.UseWhitePaint(level, 4) }).Decide(),
                    level < 90 ? 34662u : 34689u, 34676);
                Expect((paint with { Paint = Pictomancer.UseWhitePaint(level, 0) }).Decide(), 34689, 34676);
                var weapon = paint with { Creature = true };
                var landscape = weapon with { Weapon = true };
                var full = landscape with { Landscape = true };
                var ready = holy with { Result = Availability.Ready };
                if (paint.RecoverHoly(holy, 299, true, Motif) != Motif(34689) ||
                    weapon.RecoverHoly(holy, 0, true, Motif) != Motif(34690) ||
                    landscape.RecoverHoly(holy, 0, true, Motif) != Motif(34691) ||
                    full.RecoverHoly(holy, 0, true, NoProbe) != holy ||
                    paint.RecoverHoly(holy, 300, true, NoProbe) != holy ||
                    paint.RecoverHoly(holy, 0, false, NoProbe) != holy ||
                    paint.RecoverHoly(ready, 0, true, NoProbe) != ready ||
                    paint.RecoverHoly(holy, 0, true, b => Motif(b) with { Result = Availability.Blocked }) != holy ||
                    paint.RecoverHoly(holy, 0, true, b => Motif(b) with { Adjusted = b }) != holy ||
                    paint.RecoverHoly(holy, 0, true, b => b == 34689 ? default : Motif(b)) != Motif(34690))
                    throw new Exception("Unsafe Holy recovery");
                Expect((paint with { Hammer = true }).Decide(), 34678, 34676);
                Expect((paint with { Subtractive = true }).Decide(), group ? 34659u : 34653u, 34676);
                if (level >= 90) Expect((paint with { BlackPaint = true }).Decide(), 34663, 34676);
                if (level == 100) Expect((paint with { Prism = true }).Decide(), 34681, 34676);
            }
        }
        Console.WriteLine($"{count} caster scenarios, job probes and aliases passed");
    }
}
