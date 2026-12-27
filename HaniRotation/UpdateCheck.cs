#nullable enable
using System;
using System.Threading.Tasks;

namespace HaniRotation;

internal sealed class UpdateCheck(Version installed, Func<Task<Version?>> query)
{
    private Task<Version?>? pending;
    private long next;
    public string Status { get; private set; } = "Checking for updates…";
    public bool Available { get; private set; }

    // Only the window thread changes the displayed state. Never wait on an unfinished query.
    public void Refresh(long now, bool opened = false)
    {
        if (pending == null && (opened || now >= next))
        {
            pending = ReadVersion();
            Status = "Checking for updates…";
            Available = false;
        }
        if (pending is not { IsCompleted: true }) return;
        try
        {
            var latest = pending.GetAwaiter().GetResult();
            Available = latest > installed;
            Status = Available ? $"Update available · v{latest}" : "Up to date";
            next = now + 600_000;
        }
        catch (Exception)
        {
            Status = "Update check unavailable";
            next = now + 60_000;
        }
        pending = null;
    }

    private async Task<Version?> ReadVersion() => await query().ConfigureAwait(false);
}
