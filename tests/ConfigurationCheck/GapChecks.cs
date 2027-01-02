using HaniRotation;
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

internal static class GapChecks
{
    private sealed class Fake : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken token)
        {
            if (req.Method != HttpMethod.Post || req.RequestUri.AbsolutePath != "/v1/gap") throw new Exception();
            return Task.FromResult(new HttpResponseMessage(Interlocked.Increment(ref Calls) == 1
                ? HttpStatusCode.TooManyRequests : HttpStatusCode.NoContent));
        }
    }

    public static void Run()
    {
        static void Check(bool ok) { if (!ok) throw new Exception("Gap check failed"); }
        Check(!new Configuration().AutoReport && !new Configuration().ReportEsuna);
        using (var es = new GapReports(new Fake()))
        {
            void Observe(long t, uint id, int more, bool slot, int click = 0) =>
                es.ObserveEsuna(t, JobId.Sage, 90, id == 0 ? null : new EsunaNotice(id, "Private Name", more),
                    true, slot, true, click);
            Observe(0, 12345678, 2, true, 1);
            Observe(500, 2, 1, false);
            Check(es.LastEsuna is { eligible:3, next:2, click:1, locked:true, reason:4, ms:500 });
            void Verify()
            {
                string json = System.Text.Json.JsonSerializer.Serialize(es.LastEsuna);
                Check(!json.Contains("Private") && !json.Contains("12345678"));
                if (Environment.GetEnvironmentVariable("HANI_SYNTHETIC") == "1") Console.WriteLine(json);
            }
            Verify();
            Observe(1300, 2, 1, false);
            Observe(2100, 3, 0, true, 2);
            Check(es.LastEsuna is { eligible:2, next:1, hotbar:false, reason:5, ms:1600 });
            Verify();
            Observe(2200, 0, 0, false);
            Check(es.LastEsuna is { eligible:1, next:0, click:2, reason:5 } && es.Pending == 3);
            Verify();
            es.ClearEsuna();
            Check(es.Pending == 0 && es.LastEsuna == null);
            Observe(3000, 4, 0, true);
            Observe(5000, 0, 0, false);
            Check(es.Pending == 0);
        }
        var main = new ActionCheck(34627,34627,Availability.Ready);
        var weave = new ActionCheck(16144,16165,Availability.Ready);
        var pick = new Guidance(34627,16144,34606);
        var frame = new Frame(pick, pick, main, weave, default, false);
        var blue = frame.Slot(16144,0,0);
        var other = blue | frame.Slot(16144,0,0) | frame.Slot(34606,0,0) |
            frame.Slot(24284,24284,0) | frame.Slot(7535,0,7535) | Cue.Party;
        Check(other == (Cue.Secondary | Cue.Approach | Cue.Heal | Cue.Mitigation | Cue.Party));
        Check(frame.Missing(other) == new Failure(2,Cue.Primary,main));
        Check(frame.Missing(other | frame.Slot(34627,0,0)) == default);
        Check(frame.Missing(Cue.None).Reason == 2);
        var blocked = frame with { Guide = pick.Filter(Availability.Blocked,Availability.Ready,Availability.Distant),
            Main = main with { Result = Availability.Blocked, Status = 42, Group = 57 } };
        Check(blocked.Missing(other).Reason == 1 && blocked.Missing(other).Check.Status == 42);
        var far = frame with { Guide = pick.Filter(Availability.Distant,Availability.Ready,Availability.Blocked) };
        Check(far.Missing(Cue.Approach) == default && far.Missing(blue).Channel == Cue.Approach);
        Check((blocked with { Reserved = true }).Missing(blue) == default);
        Check(default(Frame).Missing(Cue.None).Reason == 3);
        foreach (uint transition in new uint[]{149,158})
        {
            var only = new Guidance(0,transition,0);
            var f = new Frame(only,only,default,new(transition,transition,Availability.Ready),default,false);
            Check(f.Missing(Cue.Secondary) == default && f.Missing(Cue.None).Channel == Cue.Secondary);
        }
        var one = blocked.Missing(blue);
        var two = frame.Missing(blue);
        var three = default(Frame).Missing(Cue.None);
        GapReport Sample(Failure f,uint prev) => f.Report("0.8.0.9",JobId.Viper,100,false,16144,prev,3,0,9000,[]);
        Check(Sample(new(2,Cue.Secondary,weave),0) is { action:16144,secondary:0 });
        var spell = new ActionCheck(119,127,Availability.Blocked,RangeResult:566);
        var cast = new Failure(1,Cue.Primary,spell).Report("0.8.0.9",JobId.WhiteMage,50,false,
            0,119,4,0,9176,[],true,127) with { ms=1500 };
        Check(cast is { action:119,adjusted:127,rangeResult:566,casting:true,castAction:127 });
        Check(spell.ToString().Contains("range/LoS 566"));
        Check(Sample(three,0) is {adjusted:0,rangeResult:null,casting:false,castAction:0});
        var idle = new Failure(1,Cue.Primary,new(7503,7503,Availability.Blocked,579,RangeResult:0))
            .Report("0.8.0.9",JobId.RedMage,60,false,0,0,6,48,9500,[],false,7507) with { ms=1500 };
        Check(idle is {status:579,rangeResult:0,casting:false,castAction:0});
        if (Environment.GetEnvironmentVariable("HANI_SYNTHETIC") == "1")
            foreach (var sample in new[]{cast,idle})
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(sample));
        if (Environment.GetEnvironmentVariable("HANI_SYNTHETIC") == "1")
            foreach (var f in new[]{one,two,three})
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(Sample(f,0) with {ms=1500}));
        foreach(int duration in new[]{1499,1500,1501})
        {
            using var r = new GapReports();
            foreach(int t in new[]{0,800,duration}) r.Observe(t,JobId.Viper,false,one,16144,Sample,10);
            r.Observe(1510,JobId.Viper,false,default,34627,null,10);
            Check(r.Pending == (duration < 1500 ? 0 : 1));
        }
        foreach(var change in new[]{two,one with { Check = one.Check with { Button = 34628 } },
            one with { Check = one.Check with { Adjusted = 34628 } }})
        {
            using var r = new GapReports();
            r.Observe(0,JobId.Viper,false,one,0,Sample,10,true);
            r.Observe(800,JobId.Viper,false,one,0,Sample,10,true);
            Check(r.SilentMs == 800);
            r.Observe(1500,JobId.Viper,false,change,16144,Sample,10);
            Check(r.SilentMs == 0);
            r.Observe(1510,JobId.Viper,false,default,34627,null,10);
            Check(r.Pending == 0 && r.LastIncident.Contains("1510ms") && r.LastIncident.Contains("(10ms)"));
        }
        using (var r = new GapReports())
        {
            foreach(int t in new[]{0,800,1500}) r.Observe(t,JobId.Viper,false,one,16144,Sample,10);
            foreach(int t in new[]{1600,2400,3100}) r.Observe(t,JobId.Viper,false,two,16144,Sample,10);
            Check(r.Pending == 1 && r.Last is {reason:1,status:42,ms:1600,recovery:0});
            r.Observe(3200,JobId.Viper,false,default,34627,null,10);
            Check(r.Pending == 2 && r.Last is {reason:2,ms:1600,recovery:34627});
            r.Clear();
            foreach(int t in new[]{0,900,2000,2900}) r.Observe(t,JobId.Viper,false,one,0,Sample,10);
            r.Observe(3000,JobId.None,false,default,0,null);
            Check(r.Pending == 0);
            foreach(int t in new[]{4000,4900,5600}) r.Observe(t,JobId.Viper,false,one,0,null,10);
            r.Observe(5700,JobId.None,false,default,0,null);
            Check(r.Pending == 0);
        }
        int jobs = 0;
        foreach (var job in Enum.GetValues<JobId>())
        {
            if (job == JobId.None) continue;
            jobs++;
            foreach (uint id in new uint[] { 7, 1060, 4470 })
            {
                Check(Guidance.SpellSilence(id) && Guidance.Incapacitation(id, true, false) == "");
                Check(Guidance.SilenceBlock(Guidance.SpellSilence(id), 581, 2));
            }
            Check(!Guidance.SilenceBlock(false, 581, 2) && !Guidance.SilenceBlock(true, 579, 2));
            Check(!Guidance.SilenceBlock(true, 581, 3) && !Guidance.SilenceBlock(true, 581, 4));
            Check(!Guidance.SpellSilence(1347) && Guidance.Incapacitation(1347, true, true) != "");
            Check(Guidance.Incapacitation(216, true, false) == "" && Guidance.Incapacitation(13, true, false) == "");
            Check(Guidance.Incapacitation(487, false, true) == "");
            var candidate = new Guidance(7503, 7517, 0);
            var usable = candidate.Filter(Availability.Blocked, Availability.Ready, Availability.Blocked);
            var blockedSpell = new ActionCheck(7503,7503,Availability.Blocked,581,SilenceBlocked:true);
            var partial = new Frame(candidate,usable,blockedSpell,new(7517,7517,Availability.Ready),default,false);
            Check(usable.Primary == 0 && usable.Secondary == 7517 && partial.Missing(Cue.Secondary) == default);
            Check(partial.Missing(Cue.None) is { Reason: 2, Channel: Cue.Secondary });
            Check((partial with { Main = blockedSpell with { SilenceBlocked = false } }).Missing(Cue.Secondary).Reason == 1);
            Check((partial with { Attempt = new(7503,0,0), Guide = default, Weave = default }).Missing(Cue.None) == default);
            Check(Guidance.Incapacitation(511) == "Fire Toad");
            // Pending, cosmetic/unspecified and damage-boosting forms still allow guidance.
            foreach (uint form in new uint[] { 1009, 1045, 1101, 1102, 1103, 1105, 1744, 3597, 3601, 5059 })
                Check(Guidance.Incapacitation(form, true, false) == "");
            Check(Guidance.Check(7503, 0, 10, 25, 565) == Availability.Distant);
            foreach (uint status in new uint[] { 371, 439, 441, 511, 565, 613, 644, 998, 999, 1134, 1292,
                1356, 1546, 2305, 2671, 2727, 3085, 3502, 4583, 4586, 5317,
                1, 2, 3, 4, 11, 1047, 1283, 1055, 783, 930, 3408, 991, 5174,
                66, 296, 401, 423, 486, 487, 996, 1257, 1347 })
            {
                bool sheetLock = status is 66 or 296 or 401 or 423 or 486 or 487 or 996 or 1257 or 1347;
                Check(Guidance.Incapacitation(status, sheetLock, sheetLock).Length != 0);
                if (status == 3408) Check(Guidance.Incapacitation(status) == "Stun");
                if (status == 991) Check(Guidance.Incapacitation(status) == "Seduced");
                if (status == 5174) Check(Guidance.Incapacitation(status) == "Forced March");
                Check(Guidance.Incapacitation(7) == "");
                Check(Guidance.Incapacitation(579) == "" && Guidance.Incapacitation(1234) == "" &&
                    Guidance.Incapacitation(1235) == "");
                using var paused = new GapReports();
                uint action = job == JobId.RedMage ? (status == 783 ? 7511u : 7510u) : Jobs.Probe(job);
                var blocked579 = new Failure(1,Cue.Primary,new(action,action,Availability.Blocked,579,RangeResult:status == 511 ? 565 : 0));
                GapReport CaptureBlocked(Failure f,uint prev) =>
                    f.Report("0.8.0.17",job,52,false,0,prev,4,0,9600,[]);
                void ObserveBlocked(long now) => paused.Observe(now,job,false,blocked579,0,CaptureBlocked,10,true);
                ObserveBlocked(0);
                ObserveBlocked(800);
                for (int t=1000;t<=15000;t+=500) paused.PausePve(t);
                Check(paused.Pending == 0 && paused.SilentMs == 0);
                ObserveBlocked(15001);
                ObserveBlocked(15801);
                ObserveBlocked(16500);
                Check(paused.SilentMs == 1499 && paused.Pending == 0);
                ObserveBlocked(16501);
                paused.PausePve(16900);
                Check(paused.Pending == 1 && paused.Last is { status:579, ms:1500, previous:0, pvp:false });
            }
            var fake = new Fake();
            using var r = new GapReports(fake);
            GapReport Capture(Failure failure, uint prev) => new("0.0.0.0",(uint)job,100,0,failure.Reason,Jobs.Probe(job),
                0,prev,0,0,3,2000,1,0,9000,[123],failure.Check.Adjusted,null,false,0);
            r.Observe(0,job,false,default,11,null);
            r.Observe(100,job,false,one,0,Capture);
            r.Observe(900,job,false,one,0,Capture);
            r.Observe(1400,job,false,default,12,null);
            Check(r.Pending == 0);
            r.Observe(1500,job,false,two,0,Capture);
            r.Observe(2400,job,false,two,0,Capture);
            r.Observe(3000,job,false,two,0,Capture);
            r.Observe(3450,job,false,default,13,null);
            Check(r.Pending == 1 && r.Last is { previous:12, recovery:13, ms:1950, reason:2 });
            r.Pump(4000,true);
            Check(fake.Calls == 0);
            if (job == JobId.Viper)
            {
                if (Environment.GetEnvironmentVariable("HANI_SYNTHETIC") == "1")
                    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(r.Last));
                r.Pump(5000,false);
                Check(SpinWait.SpinUntil(()=>fake.Calls == 1,2000));
                long clock = 5000;
                Check(SpinWait.SpinUntil(()=>{ clock += 70000; r.Pump(clock,false); return r.Sent==1; },2000));
                Check(fake.Calls==2 && r.Pending==0);
            }
            r.Clear();
            Check(r.Pending == 0 && r.Last == null);
            GapReport Empty(Failure failure, uint prev) => Capture(failure,prev) with { action=0, status=0, recast=0 };
            r.Observe(0,job,false,three,0,Empty,10);
            r.Observe(800,job,false,three,0,Empty,10);
            r.Observe(900,job,false,three,0,Empty,20);
            r.Observe(1700,job,false,three,0,Empty,20);
            r.Observe(1800,JobId.None,false,default,0,null);
            Check(r.Pending == 0);
            r.Observe(1900,job,false,three,0,Empty,20);
            r.Observe(2700,job,false,three,0,Empty,20);
            r.Observe(3400,job,false,three,0,Empty,20);
            r.Observe(3500,JobId.None,false,default,0,null);
            Check(r.Pending == 1 && r.Last is { reason:3, action:0, ms:1500, recovery:0 });
        }
        Check(jobs == 21);
        Console.WriteLine("Channel, mixed incident and gap checks passed for 21 jobs, consent default, threshold, recovery, combat hold, retry and clearing.");
    }
}
