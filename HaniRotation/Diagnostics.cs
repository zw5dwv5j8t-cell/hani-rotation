using System;

namespace HaniRotation;

[Flags]
internal enum Cue { None = 0, Primary = 1, Secondary = 2, Approach = 4, Heal = 8, Party = 16, Mitigation = 32, Incoming = 64 }

internal readonly record struct ActionCheck(uint Button, uint Adjusted, Availability Result, uint Status = 0,
    int RecastMs = 0, int Group = 0, bool CheckRecast = false, bool Ability = false, bool Preview = false,
    long? RangeResult = null, uint InitialStatus = 0)
{
    public override string ToString() => Button == 0 ? "-" :
        $"{Button}→{Adjusted} {Result} status {Status} · group {Group} {RecastMs}ms" +
        (CheckRecast ? " recast" : "") + (Ability ? " ability" : "") +
        (Preview ? $" preview from {InitialStatus}" : "") + (RangeResult is long code ? $" range/LoS {code}" : " range/LoS n/a");
}

internal readonly record struct Failure(int Reason, Cue Channel, ActionCheck Check)
{
    public GapReport Report(string version, JobId job, int level, bool aoe, uint secondary, uint previous,
        int distance, int gauge, uint mp, uint[] buffs, bool casting = false, uint castAction = 0) =>
        new(version, (uint)job, level, aoe ? 1 : 0, Reason, Check.Button,
            Channel == Cue.Secondary || Reason == 3 ? 0 : secondary, previous, 0, 0,
            Math.Clamp(distance,0,100), Check.RecastMs, Check.Status, gauge, mp, buffs,
            Check.Adjusted, Check.RangeResult, casting, casting ? castAction : 0);

    public override string ToString() => $"{Channel} {Check.Button}→{Check.Adjusted} " +
        (Reason == 1 ? "blocked" : Reason == 2 ? "unmatched" : "empty");
}

internal readonly record struct Frame(Guidance Attempt, Guidance Guide, ActionCheck Main, ActionCheck Weave,
    ActionCheck Range, bool Reserved)
{
    public Cue Slot(uint button, uint heal, uint mitigation)
    {
        if (button == 0) return Cue.None;
        // Match the outline color priority. A covered damage cue was not drawn.
        if (button == mitigation) return Cue.Mitigation | (button == heal ? Cue.Heal : Cue.None);
        if (button == heal) return Cue.Heal;
        if (button == Guide.Primary) return Cue.Primary;
        if (button == Guide.Secondary) return Cue.Secondary;
        return button == Guide.Approach ? Cue.Approach : Cue.None;
    }

    public uint Visible(Cue drawn) => (drawn & Cue.Primary) != 0 ? Guide.Primary :
        (drawn & Cue.Approach) != 0 ? Guide.Approach : (drawn & Cue.Secondary) != 0 ? Guide.Secondary : 0;

    public Failure Missing(Cue drawn)
    {
        if (Reserved) return default;
        if (Attempt.Primary != 0)
        {
            if (Guide.Primary != 0) return MissingSlot(Cue.Primary, Main);
            if (Guide.Approach == Attempt.Primary) return MissingSlot(Cue.Approach, Main);
            return new(1, Cue.Primary, Main);
        }
        // Standalone transitions and repositioning are useful guidance in their own right.
        if (Visible(drawn) != 0) return default;
        if (Guide.Approach != 0) return MissingSlot(Cue.Approach, Range);
        if (Guide.Secondary != 0) return MissingSlot(Cue.Secondary, Weave);
        if (Attempt.Secondary != 0) return new(1, Cue.Secondary, Weave);
        if (Attempt.Approach != 0) return new(1, Cue.Approach, Range);
        return new(3, Cue.None, default);

        Failure MissingSlot(Cue channel, ActionCheck check) =>
            (drawn & channel) != 0 ? default : new(2, channel, check);
    }
}
