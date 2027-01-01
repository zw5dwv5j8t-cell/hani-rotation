#nullable enable
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace HaniRotation;

// Only these fields cross the network. All game reads happen on the draw thread.
internal interface IReport { }
internal sealed record EsunaReport(string version, uint job, int level, int eligible, int next,
    bool banner, bool hotbar, bool locked, int click, int ms) : IReport
{
    public int reason => banner && hotbar && click != 2 ? 4 : 5;
    public uint action => Healing.Esuna;
    public int aoe => 0;
}

internal sealed record GapReport(string version, uint job, int level, int aoe, int reason,
    uint action, uint secondary, uint previous, uint recovery, int ms, int distance,
    int recast, uint status, int gauge, uint mp, uint[] buffs, uint adjusted, long? rangeResult, bool casting, uint castAction) : IReport
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool pvp { get; init; }
}

internal sealed class GapReports : IDisposable
{
    private readonly Queue<IReport> queue = new();
    internal GapReports(HttpMessageHandler? handler = null)
    {
        http = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            { Timeout = TimeSpan.FromSeconds(8) };
    }
    private readonly HttpClient http;
    private CancellationTokenSource? cancel;
    private enum Result { Sent, Retry, Invalid }
    private Task<Result>? sending;
    private long next, start, last, incidentStart;
    private Failure first, latest;
    public string LastIncident { get; private set; } = "";
    private long? silentSince;
    public long SilentMs => silentSince is long since ? last - since : 0;
    private ulong lastTarget;
    private uint previous;
    private JobId job;
    private bool aoe, tracking, pvp;
    private GapReport? sample;
    public int Pending => queue.Count;
    public int Sent { get; private set; }
    public GapReport? Last { get; private set; }

    // End the previous segment at its last eligible frame. Keep qualified
    // reports queued, but never count disabled time toward a new incident.
    internal void PausePve(long now) => Observe(now,JobId.None,false,default,0,null);

    public void Observe(long now, JobId current, bool groups, Failure failure, uint visible,
        Func<Failure,uint,GapReport>? capture, ulong target = 0, bool silent = false, bool inPvp = false)
    {
        if (pvp != inPvp || lastTarget != target || job != current || aoe != groups || now-last > 1000)
        {
            Finish(last, 0);
            previous = 0;
            silentSince = null;
        }
        pvp = inPvp;
        lastTarget = target;
        job = current;
        aoe = groups;
        last = now;
        silentSince = silent && current != JobId.None ? silentSince ?? now : null;
        if (failure.Reason == 0 || current == JobId.None)
        {
            Finish(now, visible);
            previous = visible;
            return;
        }
        if (!tracking)
        {
            tracking = true;
            incidentStart = start = now;
            first = failure;
        }
        else if (latest.Reason != failure.Reason || latest.Channel != failure.Channel ||
                 latest.Check.Button != failure.Check.Button || latest.Check.Adjusted != failure.Check.Adjusted)
        {
            // The wire format has one reason and action. Close only a qualified segment.
            CloseSegment(now, 0);
            start = now;
        }
        latest = failure;
        if (sample == null && now-start >= 1500 && capture != null)
        {
            sample = capture(failure, previous);
            if (inPvp) sample = sample with { pvp = true, aoe = 0 };
        }
    }

    private void Finish(long now, uint recovery)
    {
        if (!tracking) return;
        LastIncident = $"{(pvp ? "PvP" : "PvE")} · {now-incidentStart}ms · first {first} · last {latest} ({now-start}ms)";
        CloseSegment(now, recovery);
        tracking = false;
    }

    private void CloseSegment(long now, uint recovery)
    {
        if (sample != null)
        {
            Last = sample with { ms = (int)Math.Clamp(now-start,1500,600000), recovery = recovery };
            if (queue.Count >= 50) queue.Dequeue();
            queue.Enqueue(Last);
        }
        sample = null;
    }

    private uint esunaId;
    private long esunaStart, esunaLast;
    private EsunaReport? activeEsuna;
    public EsunaReport? LastEsuna { get; private set; }

    internal void ObserveEsuna(long now, JobId current, int level, EsunaNotice? notice,
        bool banner, bool hotbar, bool locked, int click)
    {
        int count = notice?.More + 1 ?? 0;
        if (activeEsuna is { } e)
        {
            bool continuous = now - esunaLast <= 1000 && e.job == (uint)current && e.level == level;
            if (!continuous || notice?.Id != esunaId || count != e.eligible || e.locked != locked)
            {
                long elapsed = (continuous ? now : esunaLast) - esunaStart;
                if ((elapsed >= 1500 || e.click != 0) && queue.Count < 50)
                {
                    LastEsuna = e with { next = continuous ? count : -1, ms = (int)Math.Clamp(elapsed, 0, 600000) };
                    queue.Enqueue(LastEsuna);
                }
                activeEsuna = null;
                esunaId = 0;
            }
        }
        if (notice is not { } target || current == JobId.None) return;
        if (activeEsuna == null)
        {
            esunaId = target.Id;
            esunaStart = now;
            activeEsuna = new(typeof(GapReports).Assembly.GetName().Version!.ToString(), (uint)current,
                level, count, -1, banner, hotbar, locked, click, 0);
        }
        else if (click != 0 || banner && !activeEsuna.banner || hotbar && !activeEsuna.hotbar)
            activeEsuna = activeEsuna with { banner = activeEsuna.banner || banner,
                hotbar = activeEsuna.hotbar || hotbar, click = Math.Max(click, activeEsuna.click) };
        esunaLast = now;
    }

    internal void ClearEsuna()
    {
        activeEsuna = LastEsuna = null;
        esunaId = 0;
        if (inFlight is EsunaReport) cancel?.Cancel();
        int n = queue.Count;
        while (n-- > 0) if (queue.Dequeue() is GapReport damage) queue.Enqueue(damage);
    }

    public void Pump(long now, bool combat)
    {
        if (sending is { IsCompleted: true })
        {
            var result = sending.IsCompletedSuccessfully ? sending.Result : Result.Retry;
            if (result == Result.Sent) Sent++;
            if (result != Result.Retry && queue.TryPeek(out var head) && ReferenceEquals(head, inFlight))
                queue.Dequeue();
            inFlight = null;
            sending = null;
            cancel?.Dispose();
            cancel = null;
            next = now + (result == Result.Retry ? 60000 : 5000);
        }
        if (combat || sending != null || queue.Count == 0 || now < next) return;
        var item = queue.Peek();
        cancel = new();
        var token = cancel.Token;
        sending = Task.Run(() => Send(item, token));
        inFlight = item;
    }

    private IReport? inFlight;
    private async Task<Result> Send(IReport item, CancellationToken token)
    {
        try
        {
            using var body = new StringContent(JsonSerializer.Serialize(item, item.GetType()), Encoding.UTF8, "application/json");
            using var result = await http.PostAsync("https://hani-rotation-gaps.zw5dwv5j8t.workers.dev/v1/gap",body,token).ConfigureAwait(false);
            return result.StatusCode switch
            {
                HttpStatusCode.NoContent => Result.Sent,
                HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge => Result.Invalid,
                _ => Result.Retry
            };
        }
        catch (Exception) { return Result.Retry; }
    }

    public void Clear()
    {
        cancel?.Cancel();
        cancel?.Dispose();
        cancel = null;
        sending = null;
        inFlight = sample = Last = null;
        tracking = false;
        previous = 0;
        silentSince = null;
        LastIncident = "";
        queue.Clear();
        ClearEsuna();
        Sent = 0;
    }
    public void Dispose() { Clear(); http.Dispose(); }
}
