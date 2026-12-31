namespace HaniRotation;

// Recompute from the live frame. Instant actions have no cast bar, so use the
// second half of the shared recast. Never extrapolate a job's independent timer.
internal readonly record struct NextGlobal(float Delay)
{
    internal static NextGlobal Read(int group, float total, float left, bool casting, CastLookahead cast)
    {
        if (!casting) cast = default;
        if (casting && cast.Button == 0) return default;
        float gcd = group == 57 && float.IsFinite(total) && left > 0 && left <= total &&
            (casting || left <= total / 2) ? left : 0;
        return new(System.Math.Max(gcd, cast.Remaining));
    }

    internal static bool TimedTool(uint button) =>
        button is 24380 or 24381 or 16498 or 16499 or 24289 or 16146 or 25760
            or 15997 or 15998 or 25800 or 25788 or 2872;

    internal float DotAtNext(JobId job, CastLookahead cast, float duration) =>
        cast.Button == 0 || cast.Button == Jobs.Probe(job) ? After(duration) : duration;

    internal float After(float seconds) => System.Math.Max(0, seconds - Delay);
    internal bool Lasts(float seconds) => seconds <= 0 || seconds > Delay;
    internal uint Combo(uint action, float timer) => timer > Delay ? action : 0;
    internal bool Ready(float left) => left >= 0 && left <= Delay;

    // Only selected primary GCD tools may be rechecked without their recast.
    // The second status check still enforces costs and action requirements.
    internal bool CanPreview(uint button, float left, bool ability, bool dancing) =>
        !ability && !dancing && left > 0 && Ready(left) &&
        (TimedTool(button) || button is 34620 or 34623); // Viper has its own combo fallback.
}
