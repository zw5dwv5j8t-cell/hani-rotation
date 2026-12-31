using System;
using System.Collections.Generic;
using HaniRotation;
using static HaniRotation.JobId;

internal static class PreviewChecks
{
    internal static void Run()
    {
        var next = NextGlobal.Read(57, 2.5f, 1.25f, false, default);
        if (next.Delay != 1.25f || NextGlobal.Read(57,2.5f,1.26f,false,default) != default ||
            NextGlobal.Read(12,2.5f,1,false,default) != default ||
            NextGlobal.Read(57,2.5f,1,true,default) != default ||
            NextGlobal.Read(57,2.5f,1,true,new(119,.4f)).Delay != 1 ||
            NextGlobal.Read(57,2.5f,.2f,true,new(119,.8f)).Delay != .8f ||
            next.Combo(9,1.3f) != 9 || next.Lasts(1.25f) || !next.Lasts(0) ||
            !next.CanPreview(16498,1.25f,false,false) || next.CanPreview(16498,1.26f,false,false) ||
            next.CanPreview(16498,1,true,false) || next.CanPreview(15998,1,false,true) ||
            next.CanPreview(999,1,false,false) || next.CanPreview(16498,0,false,false))
            throw new Exception("Invalid PvE preview window or cooldown bypass");

        var iaijutsu = CastLookahead.Read(true,7489,.75f,1.5f,true);
        var communio = CastLookahead.Read(true,24398,.75f,1.5f,true);
        if (!iaijutsu.SpendsSen || communio.LemureAtCompletion(1) != 0 ||
            CastLookahead.Read(true,7489,.75f,1.5f,false).SpendsSen ||
            CastLookahead.Read(false,24398,.75f,1.5f,true).LemureAtCompletion(1) != 1 ||
            NextGlobal.Read(57,0,0,false,iaijutsu) != default ||
            next.DotAtNext(WhiteMage,new(120,.5f),4) != 4 ||
            next.Ready(float.NaN) || next.Ready(-1) || !next.Ready(0))
            throw new Exception("Stale cast or invalid timer affected the preview");

        var jobs = new HashSet<JobId>();
        void Check(JobId job, Guidance guide, uint expected)
        {
            if (!jobs.Add(job) || guide.Primary != expected)
                throw new Exception($"Preview {job}: expected {expected}, got {guide}");
        }
        Tank TankAt(uint combo) => new(100,false,next.Combo(combo,1));
        Check(Paladin, TankAt(9).Paladin(0,false,false,false,false,0),9);
        Check(Warrior, new Tank(100,false,37).Warrior(0,next.After(11),false,false,false,0),45);
        Check(DarkKnight, TankAt(3617).DarkKnight(0,false,false,0),3617);
        Check(Gunbreaker, TankAt(0).Gunbreaker(2,0,false,false,false,next.Ready(1),0),25760);
        var melee = new Melee(100,false,0);
        Check(Monk, melee.Monk(next.Lasts(1),false,1,1,1,false,0),53);
        Check(Dragoon, (melee with { Combo=75 }).Dragoon(next.After(11),20,0),87);
        Check(Ninja, melee.Ninja(0,false,next.Lasts(1),false,0),2240);
        Check(Samurai, melee.Samurai(true,false,false,false,next.After(6),false,0),7867);
        Check(Reaper, melee.Reaper(20,false,false,0,false,next.Ready(1),false,0),24380);
        Check(Viper, melee.Viper(34606,false,false,false,0,false,false,0,0,next.Ready(1)),34620);
        Check(JobId.Dancer, new Dancer(100,false,0,0,0) { StandardReady=next.Ready(1) }.Decide(),15997);
        Check(JobId.Bard, new Bard(100,false,next.After(5),20,0).Decide(),3560);
        Check(JobId.Machinist, new Machinist(100,false,0,0,0) { Drill=next.Ready(1) }.Decide(),16498);
        Healer Refresh(JobId job) => new(100,false,next.DotAtNext(job,default,4));
        Check(WhiteMage, Refresh(WhiteMage).WhiteMage(false,false,false,false),121);
        Check(Scholar, Refresh(Scholar).Scholar(false,false,false),17864);
        Check(Astrologian, Refresh(Astrologian).Astrologian(false,false,false),3599);
        Check(Sage, Refresh(Sage).Sage(false,false,false,false),24290);
        Check(JobId.BlackMage, new BlackMage(100,false,10000,true,false,0) { Thunder=next.Lasts(1) }.Decide(),3577);
        Check(JobId.Summoner, new Summoner(100,false) { Pet=true, Charge=next.Ready(1) }.Decide(),25800);
        Check(JobId.Pictomancer, new Pictomancer(100,false) { Prism=next.Lasts(1) }.Decide(),34689);
        Check(RedMage, new Rotation(100,0,0,false,false,false,true,false,next.Combo(7504,1),7503,7505,7507,false,false).Decide(),7503);
        if (jobs.Count != 21) throw new Exception("Missing PvE preview coverage");
        Console.WriteLine("PvE preview window, cooldown guards and 21 job scenarios passed.");
    }
}
