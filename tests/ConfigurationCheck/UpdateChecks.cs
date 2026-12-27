#nullable enable
using System;
using System.Threading.Tasks;
using HaniRotation;

internal static class UpdateChecks
{
    internal static void Run()
    {
        var installed = new Version(1, 0);
        int calls = 0;
        var check = new UpdateCheck(installed, () => ++calls switch
        {
            1 => Task.FromResult<Version?>(null),
            2 => Task.FromResult<Version?>(new Version(1, 1)),
            3 => throw new InvalidOperationException(),
            _ => Task.FromResult<Version?>(installed)
        });
        check.Refresh(0, true);
        check.Refresh(599999);
        if (calls != 1 || check.Available || check.Status != "Up to date") throw new Exception("Update throttle");
        check.Refresh(600000);
        if (!check.Available || !check.Status.Contains("v1.1")) throw new Exception("Update missing");
        check.Refresh(600001, true);
        if (check.Available || !check.Status.Contains("unavailable")) throw new Exception("Failed check");
        check.Refresh(660001);
        if (calls != 4 || check.Available || check.Status != "Up to date") throw new Exception("Update retry");
        var wait = new TaskCompletionSource<Version?>();
        var delayed = new UpdateCheck(installed, () => { calls++; return wait.Task; });
        delayed.Refresh(0, true);
        delayed.Refresh(1, true);
        if (calls != 5 || delayed.Available) throw new Exception("Overlapping queries");
        wait.SetResult(new Version(0, 9));
        delayed.Refresh(2);
        if (delayed.Available || delayed.Status != "Up to date") throw new Exception("Older version");
        Console.WriteLine("Update status, retry, timing and pending query checks passed.");
    }
}
