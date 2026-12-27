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
        Check(!new Configuration().AutoReport);
        Check(GapReports.Reason(false,0,false,false)==0);
        Check(GapReports.Reason(true,0,false,false)==3);
        Check(GapReports.Reason(true,0,true,false)==1);
        Check(GapReports.Reason(true,0,true,true)==2);
        Check(GapReports.Reason(true,11,true,true)==0);
        int jobs = 0;
        foreach (var job in Enum.GetValues<JobId>())
        {
            if (job == JobId.None) continue;
            jobs++;
            var fake = new Fake();
            using var r = new GapReports(fake);
            GapReport Capture(int reason, uint prev) => new("0.0.0.0",(uint)job,100,0,reason,Jobs.Probe(job),
                0,prev,0,0,3,2000,1,0,9000,[123]);
            r.Observe(0,job,false,0,11,null);
            r.Observe(100,job,false,1,0,Capture);
            r.Observe(900,job,false,1,0,Capture);
            r.Observe(1400,job,false,0,12,null);
            Check(r.Pending == 0);
            r.Observe(1500,job,false,2,0,Capture);
            r.Observe(2400,job,false,2,0,Capture);
            r.Observe(3000,job,false,2,0,Capture);
            r.Observe(3450,job,false,0,13,null);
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
            GapReport Empty(int reason, uint prev) => Capture(reason,prev) with { action=0, status=0, recast=0 };
            r.Observe(0,job,false,3,0,Empty,10);
            r.Observe(800,job,false,3,0,Empty,10);
            r.Observe(900,job,false,3,0,Empty,20);
            r.Observe(1700,job,false,3,0,Empty,20);
            r.Observe(1800,JobId.None,false,0,0,null);
            Check(r.Pending == 0);
            r.Observe(1900,job,false,3,0,Empty,20);
            r.Observe(2700,job,false,3,0,Empty,20);
            r.Observe(3400,job,false,3,0,Empty,20);
            r.Observe(3500,JobId.None,false,0,0,null);
            Check(r.Pending == 1 && r.Last is { reason:3, action:0, ms:1500, recovery:0 });
        }
        Check(jobs == 21);
        Console.WriteLine("Gap checks passed for 21 jobs, consent default, threshold, recovery, combat hold, retry and clearing.");
    }
}
