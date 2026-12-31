using System;
using HaniRotation;
using static HaniRotation.Availability;

internal static class AuditChecks
{
    internal static void Run()
    {
        int count = 0;
        void Require(bool ok, string description)
        {
            if (!ok) throw new Exception($"Audit regression: {description}");
            count++;
        }

        var jolt = new ActionCheck(7503,37004,Ready);
        foreach (uint pull in new uint[] { 7505,7507,16524,16525 })
        {
            Require(Rotation.JoltFallback(pull,jolt,Cue.None), "missing opener");
            Require(Rotation.JoltFallback(pull,jolt with { Adjusted=7524, Result=Distant },Cue.None), "distant opener");
            Require(!Rotation.JoltFallback(pull,jolt,Cue.Primary) &&
                !Rotation.JoltFallback(pull,jolt,Cue.Approach), "visible opener wins");
            Require(!Rotation.JoltFallback(pull,jolt with { Result=Blocked },Cue.None) &&
                !Rotation.JoltFallback(pull,jolt with { Adjusted=16530 },Cue.None), "blocked or transformed Jolt");
        }
        Require(!Rotation.JoltFallback(7504,jolt,Cue.None) && !Rotation.JoltFallback(7505,default,Cue.None)
            && !Rotation.OpeningSpell(7525) && Rotation.OpeningSpell(25855), "normal pull spells only");

        foreach (var (parent, child) in new (uint,uint)[] {
            (34606,34627), (34607,34628), (34614,34629), (34615,34630),
            (3554,36952), (3556,36952), (16138,16153), (16164,36937), (25766,36949), (136,37009) })
        {
            var pick = new Guidance(child, 0, 0);
            var far = pick.Filter(Distant, Blocked, Blocked);
            Require(Jobs.NeedsAdjustment(parent, pick) && Jobs.DisplayButton(child) == pick.Primary, $"main {child}");
            Require(Jobs.NeedsAdjustment(parent, far) && Jobs.DisplayButton(child) == far.Approach &&
                Jobs.DisplayButton(parent) != far.Approach, $"approach {child}");
        }
        Require(Jobs.NeedsAdjustment(34606, new(75, 0, 34627)) && Jobs.DisplayButton(34628) != 34627, "separate approach and wrong child");
        Require(Jobs.NeedsAdjustment(16164, new(0, 0, 36937)) && Jobs.DisplayButton(36939) == 36937, "Reign continuation");
        foreach (var (st, area, finish) in new (uint,uint,uint)[] {
            (7505,16524,7525), (7507,16525,7526), (7503,7509,16530), (7503,7509,25858) })
        {
            foreach (var (want, other) in new[] { (st,area), (area,st) })
            {
                Require(Jobs.RedMageDisplay(want, finish, other, finish) == want, $"alternate {finish}");
                Require(Jobs.RedMageDisplay(want, finish, Jobs.Button(finish), finish) == want, $"direct {finish}");
                Require(Jobs.RedMageDisplay(want, want, other, other) != want, "ordinary spells stay distinct");
                Require(Jobs.RedMageDisplay(want, finish, other, other) == 0, "inactive replacement");
            }
        }
        Require(Jobs.RedMageDisplay(7503, 16530, 7509, 25858) == 0, "wrong follow-up");
        Require(Jobs.RedMageDisplay(7505, 7525, 16525, 7526) != 7505, "wrong color");

        var dragoon = new Melee(100, false, 75);
        Require(Melee.PowerSurge == 2720 && dragoon.Dragoon(10,9,0).Primary == 87 &&
            dragoon.Dragoon(11,9,0).Primary == 78 && dragoon.Dragoon(11,8,0).Primary == 87, "Power Surge and DoT thresholds");
        Require(new Melee(18,false,75).Dragoon(11,0,0).Primary == 78 &&
            new Melee(50,false,75).Dragoon(11,0,0).Primary == 87, "synced DoT");

        var emergency = Healing.Choose(new Patient[] {new(2,1,9,true,3)}, new Configuration(),
            1, JobId.Sage, 100, false, (action, _) => action == 24284, true);
        Require(emergency.Emergency && emergency.ReservesEukrasia(24291) && !emergency.ReservesEukrasia(24284), "primed emergency");
        foreach (bool group in new[] { false, true })
        {
            var damage = new Healer(100, group, 0).Sage(true,false,false,true);
            var warning = Heal.ResolveWarning(24286, emergency.Emergency && emergency.ReservesEukrasia(24291));
            var result = emergency.ResolveShield(true, warning, damage);
            Require(warning == 0 && result.Heal == emergency && result.Damage == new Guidance(0,37033,0), "emergency wins, keep Psyche");
            Require(emergency.ResolveShield(false,0,damage).Damage == damage, "ordinary heal");
            Require(default(Heal).ResolveShield(false,24290,damage).Damage.Primary == 0, "mitigation prep");
            Require(new Heal(24284,2,false,true).ResolveShield(true,24286,damage).Heal == default, "group before preventive");
        }
        Require(Heal.ResolveWarning(24298,true) == 24298, "compatible mitigation");
        foreach (uint adjusted in new uint[] {24292,37034})
            Require(new Heal(24286,7,false).ReservesEukrasia(adjusted), "primed party heal");

        foreach (uint spell in new uint[] { 34653, 34654, 34655, 34659, 34660, 34661, 34663, 34688 })
            Require(Pictomancer.IsTimedSpell(spell), $"Pictomancer timed spell {spell}");
        foreach (uint other in new uint[] { 34650, 34656, 34662, 34664, 34683, 34689, 35347, 3573 })
            Require(!Pictomancer.IsTimedSpell(other), $"Preserve recast for {other}");
        Require(Pictomancer.ReadyByNextCast(2.5f, 2.5f) && Pictomancer.ReadyByNextCast(1, 2),
            "Preview spell ready by next cast");
        Require(!Pictomancer.ReadyByNextCast(3, 2) && !Pictomancer.ReadyByNextCast(0, 2)
            && !Pictomancer.ReadyByNextCast(1, 0), "Retain independent cooldown and non-recast blocks");

        int saves = 0;
        var pending = new PendingSettings(() => saves++);
        pending.Flush();
        Require(saves == 0, "no write on unchanged close");
        for (int i = 0; i < 100; i++) pending.Changed();
        Require(saves == 0, "no writes during drag");
        pending.Flush();
        pending.Flush();
        Require(saves == 1, "edit completion and close save once");
        pending.Changed();
        pending.Flush();
        Require(saves == 2, "unload during next drag");

        foreach (var (parent, child) in new (uint,uint)[] { (7520,37005), (7521,37007), (36921,36922) })
        {
            Require(Jobs.DisplayButton(parent) == Jobs.Button(parent), "unchanged parent");
            Require(Jobs.DisplayButton(child) == child && Jobs.DisplayButton(parent) != child,
                "transformed or separately bound follow-up");
        }

        var holy = new Healer(100, true, 0).WhiteMage(false, false, false, false);
        Require(holy.Filter(Guidance.Check(25860, 0, 20, 0, null), Blocked, Blocked)
            == new Guidance(0, 0, 139), "Holy III outside radius");
        Require(Guidance.Check(25860, 0, 8, 0, null) == Ready, "Holy edge");
        Require(Guidance.Check(25866, 0, 6, 0, null) == Distant, "Art of War II");
        Require(Guidance.Check(37032, 0, 6, 0, null) == Distant, "Eukrasian Dyskrasia");
        Require(Guidance.Check(7520, 0, 30, 0, null) == Ready, "self buff");
        Require(Guidance.Check(121, 1, 2, 25, null) == Blocked, "cost failure");
        Require(Guidance.Check(3577, 1, 2, 25, null) == Blocked, "locked action");
        foreach (var (spell, distance) in new (uint,float)[] { (7507,2), (7511,0) })
        {
            var result = Guidance.Check(spell,0,distance,25,565);
            var main = new ActionCheck(spell,spell,result,RangeResult:565,Distance:distance,Reach:25);
            var attempt = new Guidance(spell,0,0);
            var guide = attempt.Filter(result,Blocked,Blocked);
            Require(guide == new Guidance(0,0,spell), "565 gives orange even at short estimated distance");
            Require(new Frame(attempt,guide,main,default,default,false).Missing(Cue.Approach) == default,
                "drawn orange cue is not a gap");
            Require(main.RangeMismatch && main.ToString().Contains("565 out of range") &&
                !(main with { Distance=26 }).RangeMismatch, "local range evidence");
        }
        foreach (var job in Enum.GetValues<JobId>())
        {
            if (job == JobId.None) continue;
            uint id = Jobs.Probe(job);
            Require(id != 0 && Guidance.Check(id,0,1,25,565) == Distant &&
                Guidance.Check(id,579,1,25,565) == Blocked &&
                Guidance.Check(id,0,30,25,562) == Blocked &&
                Guidance.Check(id,0,30,25,563) == Blocked &&
                Guidance.Check(id,0,30,25,566) == Distant &&
                Guidance.Check(id,0,1,25,566) == Blocked &&
                Guidance.Check(id,0,1,25,0) == Ready, $"range guards {job}");
        }
        Require(Guidance.Check(9, 0, 10, 3, 565) == Distant, "melee range");
        Require(Guidance.Check(9, 0, 2, 3, 562) == Blocked, "line of sight");
        Require(new Guidance(9, 20, 0).Filter(Blocked, Ready, Blocked) == new Guidance(0, 20, 0), "blue only");
        Require(!Guidance.CheckRecast(false, 57) && Guidance.CheckRecast(false, 4)
            && Guidance.CheckRecast(true, 57), "GCD preview versus independent cooldown");

        foreach (int level in new[] { 29, 30, 35, 39, 40, 44, 45, 50 })
        {
            var sync = new Melee(level, false, 7477);
            Require(sync.Samurai(true,false,false,false,50,false,0).Primary == (level >= 40 ? 7479 : 7478), $"healthy bleed {level}");
            Require(sync.Samurai(true,false,false,false,0,false,0).Primary == (level >= 30 ? 7867 : 7478), $"new target {level}");
            Require((sync with { Aoe = true }).Samurai(true,false,false,false,0,false,0).Primary ==
                (level is >= 40 and < 45 ? 7479 : 7483), $"pack {level}");
        }
        Require(new Melee(35,false,7477) { FastBuffMissing = true }.Samurai(true,false,false,false,50,false,0).Primary == 7479, "Fuka");
        Require(new Melee(44,true,7479).Samurai(true,false,false,false,50,false,0).Primary == 7482, "Kasha before Oka");
        var m = new Melee(100,false,0);
        foreach (bool area in new[] { false, true })
        {
            var r = m with { Aoe = area };
            uint Step(int stacks, bool harvest, bool perfect = false, bool reaver = false) =>
                r.Reaper(40,reaver,false,stacks,false,false,perfect,0,harvest).Primary;
            Require(Step(0,false) != 24385 && Step(0,true) == 24385, "Harvest lockout");
            Require(Step(0,true,false,true) != 24385, "finish Reaver first");
            Require(Step(5,false) == (area ? 24384 : 24382) && Step(1,false) == 24398 && Step(0,false,true) == 24398, "Enshroud to Perfectio");
        }
        foreach (int gauge in new[] { 0, 49, 50 })
            Require(Melee.CanEnshroud(gauge,true) && Melee.CanEnshroud(gauge,false) == (gauge >= 50), "Ideal Host");
        Require(m.Monk(false,false,0,0,0,false,0,true).Primary == 36949 &&
            m.Monk(false,false,0,0,0,false,0,true,true).Primary == 36950, "Replies");
        Require(m.DiveFollowUp(true,false) == 36953 && m.DiveFollowUp(false,true) == 36956 &&
            m.DiveFollowUp(false,false) == 0, "dive expiry");
        Require(m.CanBunshin(50,false) && !m.CanBunshin(49,false) && !m.CanBunshin(50,true), "Bunshin");
        Require(m.SamuraiBurst(50,false,false) == 16482 && m.SamuraiBurst(50,true,true) == 36964 &&
            m.SamuraiBurst(49,true,false) == 0, "Ikishoten and Zanshin");
        Require(m.Samurai(false,false,false,false,0,false,0,true).Primary == 25781 &&
            m.Samurai(false,false,false,false,0,false,0,false,true).Primary == Jobs.Button(25782), "Namikiri");
        Require(Jobs.IsFollowUp(16482,new Guidance(0,36964,0)) && !Jobs.IsFollowUp(16482,default), "replacement");
        var d = new Dancer(100,false,0,0,0);
        Require((d with { Improvising = true }).Decide() == default && d.Decide().Primary == 15989, "Improvisation and cancellation");
        var tool = new Machinist(94,true,0,0,0) { Drill = true };
        Require(tool.Decide().Primary == 16499 && (tool with { BioblasterRemaining = 14 }).Decide().Primary == 2870 &&
            (tool with { BioblasterRemaining = 3 }).Decide().Primary == 16499 &&
            (tool with { BioblasterRemaining = 9, ToolCapped = true }).Decide().Primary == 16499, "two tool charges");
        foreach (bool groups in new[] { false, true })
        {
            var lowFire = new BlackMage(25,groups,400,true,false,0);
            Require(lowFire.Decide().Primary == (groups ? 25793u : 142u), "Transpose cooldown ice");
            Require((lowFire with { TransposeReady = true }).Decide().Secondary == 149, "Transpose priority");
            var melee = new Melee(100,groups,24373);
            var sage = new Healer(100,groups,20);
            var gun = new Machinist(100,groups,2866,0,0) { Reassemble = true };
            void Retry(Guidance preferred, Guidance alternate, uint expected)
            {
                Require(preferred.RetryWithoutTool(Blocked) && !preferred.RetryWithoutTool(Ready)
                    && !preferred.RetryWithoutTool(Distant), "only retry blocked tools");
                Require(alternate.Primary == expected && alternate.Secondary != 2876, "fallback and weave");
                Require(alternate.Filter(Blocked,Blocked,Blocked) == default, "unusable fallback hidden");
            }
            var dancer = d with { Aoe = groups };
            Retry((dancer with { StandardReady = true }).Decide(), dancer.Decide(), groups ? 15993u : 15989u);
            Retry((dancer with { TechnicalReady = true }).Decide(), dancer.Decide(), groups ? 15993u : 15989u);
            Require((dancer with { Dancing = true, Step = 15999 }).Decide().Primary == 15999 &&
                (dancer with { Dancing = true, Technical = groups }).Decide().Primary == (groups ? 15998u : 15997u), "dance steps and finishes");
            var summoner = new Summoner(50,groups) { Pet = true };
            Retry((summoner with { Charge = true }).Decide(), summoner.Decide(), groups ? 16511u : 163u);
            Retry((gun with { Saw = true }).Decide(), gun.Decide(), groups ? 2870u : 2868u);
            Retry((gun with { Anchor = true }).Decide(), gun.Decide(), groups ? 2870u : 2868u);
            var tank = new Tank(100,groups,0);
            Guidance Fang(bool start, bool down, uint chain = 0) => tank.Gunbreaker(2,chain,false,false,start,down,0);
            Retry(Fang(false,true), Fang(false,false), groups ? 16163u : 16162u);
            if (!groups) Retry(Fang(true,false), Fang(false,false), 16162);
            Require(Fang(false,false,16147).Primary == 16146, "preserve Gnashing combo");
            Retry(melee.Reaper(20,false,false,0,false,true,false,0),
                melee.Reaper(20,false,false,0,false,false,false,0),groups ? 24376u : 24374u);
            Retry(sage.Sage(false,true,false,false),sage.Sage(false,false,false,false),groups ? 24297u : 24283u);
            Retry((gun with { Drill = true }).Decide(),gun.Decide(),groups ? 2870u : 2868u);
            Require(sage.Sage(true,true,false,false) == default, "keep primed shield");
            Require(!melee.Reaper(20,true,false,0,false,true,false,0).RetryWithoutTool(Blocked), "keep Soul Reaver");
        }
        var red = new Rotation(100,0,0,false,false,false,false,false,0,37004,25855,25856,true,true)
            { Combat = true, Buffed = true, Vice = 15 };
        Require(red.Decide().Secondary == 0 && (red with { Weave = true }).Decide().Secondary == 7521, "ranged Manafication");
        Require((red with { Swordplay = true, InRange = true }).Decide() == new Guidance(7504,0,0) &&
            (red with { Combo = 45960 }).NextStrike == 7512 && (red with { Combo = 45961 }).NextStrike == 7516, "adjusted strikes");
        Console.WriteLine($"{count} audit regression checks passed");
    }
}
