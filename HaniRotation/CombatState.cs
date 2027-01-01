using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaniRotation;

internal sealed partial class CombatState(IObjectTable objects, ITargetManager targets, IJobGauges gauges, IClientState client, IPlayerState player, IBuddyList buddies, IDataManager data)
{
    public string ZoneTrace { get; private set; } = "";
    public int ZoneSlots { get; set; }
    private uint zoneAdjusted;

    public JobId Job => player.IsLoaded ? (JobId)(objects.LocalPlayer?.ClassJob.RowId ?? 0) : JobId.None;

    private static unsafe float RecastLeft(ActionManager* am, uint id) => am->IsRecastTimerActive(ActionType.Action, id)
        ? System.Math.Max(0, am->GetRecastTime(ActionType.Action, id) - am->GetRecastTimeElapsed(ActionType.Action, id)) : 0;

    public string LastSupport { get; set; } = "";
    public string LastRangeMismatch { get; private set; } = "";
    public string LastGap { get; set; } = "";
    public string Diagnostic { get; set; } = "";
    private bool silenced;
    public bool Incapacitated { get; private set; }
    public string Pause { get; private set; } = "";
    public Guidance Original { get; private set; }
    public ActionCheck OpeningJolt { get; private set; }
    public ActionCheck FirstCheck { get; private set; }
    public ActionCheck Main { get; private set; }
    public ActionCheck Weave { get; private set; }
    public ActionCheck Range { get; private set; }
    public string Resources { get; private set; } = "";
    private bool diagnostics;
    private NextGlobal nextGlobal;
    private Pictomancer painter;
    private MotifMovement movement;
    public Guidance Attempt { get; private set; }
    private readonly System.Collections.Generic.HashSet<uint> skipped = new();

    public bool InCombat => objects.LocalPlayer is { } p && (p.StatusFlags & StatusFlags.InCombat) != 0;

    public GapReport Capture(Failure failure, uint previous, bool aoe)
    {
        var p = objects.LocalPlayer!;
        var t = targets.Target;
        var buffs = new System.Collections.Generic.List<uint>(16);
        foreach (var effect in p.StatusList)
        {
            if (effect.StatusId is > 0 and <= 65535) buffs.Add(effect.StatusId);
            if (buffs.Count == 16) break;
        }
        int gauge = InPvp ? 0 : Job switch
        {
            JobId.WhiteMage => gauges.Get<WHMGauge>().BloodLily,
            JobId.Scholar => gauges.Get<SCHGauge>().Aetherflow,
            JobId.Sage => gauges.Get<SGEGauge>().Addersting,
            JobId.Warrior => gauges.Get<WARGauge>().BeastGauge,
            JobId.DarkKnight => gauges.Get<DRKGauge>().Blood,
            JobId.Gunbreaker => gauges.Get<GNBGauge>().Ammo,
            JobId.Monk => gauges.Get<MNKGauge>().Chakra,
            JobId.Ninja => gauges.Get<NINGauge>().Ninki,
            JobId.Samurai => gauges.Get<SAMGauge>().Kenki,
            JobId.Reaper => gauges.Get<RPRGauge>().Soul,
            JobId.Viper => gauges.Get<VPRGauge>().SerpentOffering,
            JobId.Dancer => gauges.Get<DNCGauge>().Esprit,
            JobId.Bard => gauges.Get<BRDGauge>().SoulVoice,
            JobId.Machinist => gauges.Get<MCHGauge>().Heat,
            JobId.BlackMage => gauges.Get<BLMGauge>().PolyglotStacks,
            JobId.Summoner => gauges.Get<SMNGauge>().AttunementCount,
            JobId.Pictomancer => gauges.Get<PCTGauge>().PalleteGauge,
            JobId.RedMage => gauges.Get<RDMGauge>().BlackMana,
            _ => 0
        };
        int distance = t == null ? 0 : (int)(System.Numerics.Vector3.Distance(p.Position,t.Position)-t.HitboxRadius);
        return failure.Report(typeof(Plugin).Assembly.GetName().Version!.ToString(), Job, player.EffectiveLevel,
            aoe, Attempt.Secondary, previous, distance, gauge, p.CurrentMp, buffs.ToArray(), p.IsCasting, p.CastActionId);
    }

    public unsafe Guidance Read(bool aoe, bool trace, bool showDetails)
    {
        diagnostics = showDetails;
        if (!diagnostics) LastRangeMismatch = "";
        Resources = "";
        OpeningJolt = FirstCheck = Main = Weave = Range = default;
        zoneAdjusted = 0;
        skipped.Clear();
        var position = Job == JobId.Pictomancer ? objects.LocalPlayer?.Position : null;
        bool stationary = movement.Stationary(position, System.Environment.TickCount64);
        var guide = Select(aoe, out uint viperCombo, out bool dancing);
        Original = Attempt = guide;
        if (zoneAdjusted == 0 && guide == default) ZoneTrace = "";
        if (guide == default) return default;
        var p = objects.LocalPlayer;
        var t = targets.Target;
        var am = ActionManager.Instance();
        if (p == null || p.Address == 0 || am == null || (!dancing && (t == null || t.Address == 0))) return IntentionalPause();

        bool opening = Job == JobId.RedMage && !p.IsCasting && !InCombat && t != null && ReportTarget == t.GameObjectId;
        ActionCheck Check(uint button, bool ability)
        {
            if (button == 0) return default;
            uint id = button == 16144 && ability ? Tank.ZoneAction(player.EffectiveLevel)
                : am->GetAdjustedActionId(button);
            if (id == 0) return new(button, 0, Availability.Blocked);
            // Group 58 in the sheet is zero-based 57 in ActionManager. Ignore only
            // the shared GCD for previews. Retain independent charge/recast checks.
            int group = am->GetRecastGroup((int)ActionType.Action, id);
            bool recast = Guidance.CheckRecast(ability, group);
            var status = am->GetActionStatus(ActionType.Action, id, 0xE000_0000, recast, ability);
            // A newly selected enemy may not yet be the action manager's implicit target.
            if (opening && !ability && status != 0 && Rotation.OpeningSpell(id))
                status = am->GetActionStatus(ActionType.Action, id, ReportTarget, recast, false);
            // Recheck only timers that finish by the next action. Preserve the existing Pictomancer window.
            bool preview = status != 0 && recast && !ability &&
                (nextGlobal.CanPreview(button, RecastLeft(am, id), ability, dancing) ||
                 Pictomancer.IsTimedSpell(id) &&
                 Pictomancer.ReadyByNextCast(RecastLeft(am, id), RecastLeft(am, Jobs.Probe(JobId.Pictomancer))));
            uint initialStatus = status;
            if (preview)
                status = am->GetActionStatus(ActionType.Action, id, 0xE000_0000, false, false);
            int ms = trace ? System.Math.Clamp((int)(RecastLeft(am,id)*1000),0,600000) : 0;
            bool silenceBlock = silenced && status == 581 &&
                data.GetExcelSheet<Lumina.Excel.Sheets.Action>().TryGetRow(id, out var action) &&
                Guidance.SilenceBlock(silenced, status, action.ActionCategory.RowId);
            if (dancing || t == null)
                return new(button, id, dancing && status == 0 ? Availability.Ready : Availability.Blocked,
                    status, ms, group, recast && !preview, ability, preview, null, initialStatus, SilenceBlocked: silenceBlock);
            float reach = ActionManager.GetActionRange(id);
            float distance = System.Numerics.Vector3.Distance(p.Position, t.Position) - t.HitboxRadius;
            long? rangeResult = reach == 0 ? null :
                ActionManager.GetActionInRangeOrLoS(id, (GameObject*)p.Address, (GameObject*)t.Address);
            var result = Guidance.Check(id, status, distance, reach, rangeResult);
            if (ability && button == 16144)
                ZoneTrace = $"Zone {id} (adjusted {zoneAdjusted}) · status {status} · {result}";
            return new(button, id, result, status, ms, group, recast && !preview, ability, preview, rangeResult, initialStatus, distance, reach, silenceBlock);
        }

        FirstCheck = Main = Check(guide.Primary, false);
        if (opening && guide.Primary is 7505 or 7507 or 16524 or 16525 && Rotation.OpeningSpell(Main.Adjusted))
            OpeningJolt = Check(7503, false);
        if (Main.Button == 34662 && Main.Result == Availability.Blocked)
        {
            Main = painter.RecoverHoly(Main, p.CurrentMp, stationary && !p.IsCasting, id => Check(id, false));
            guide = guide with { Primary = Main.Button };
        }
        while (!dancing && guide.RetryWithoutTool(Main.Result) && skipped.Add(guide.Primary))
        {
            // Recompute the weave too (e.g. Reassemble may no longer fit).
            guide = Select(aoe, out _, out dancing);
            Main = Check(guide.Primary, false);
        }
        if (Main.Result == Availability.Blocked && viperCombo != 0 && viperCombo != guide.Primary)
        {
            guide = guide with { Primary = viperCombo };
            Main = Check(viperCombo, false);
        }
        if (diagnostics && Main.RangeMismatch)
            LastRangeMismatch = $"{Jobs.Name(Job)} · Lv{player.EffectiveLevel} {(aoe ? "AoE" : "ST")} · {Main}";
        Attempt = guide;
        Weave = Check(guide.Secondary, true);
        Range = Check(guide.Approach, false);
        return guide.Filter(Main.Result, Weave.Result, Range.Result);
    }

    // Only used locally to delimit gaps. Never included in GapReport.
    public ulong ReportTarget { get; private set; }

    private Guidance IntentionalPause()
    {
        ReportTarget = 0;
        Pause = "Rotation paused";
        return default;
    }

    private unsafe Guidance Select(bool aoe, out uint viperCombo, out bool dancing)
    {
        nextGlobal = default;
        viperCombo = 0;
        dancing = false;
        ReportTarget = 0;
        Incapacitated = silenced = false;
        Pause = "Inactive";
        var p = objects.LocalPlayer;
        var t = targets.Target;
        var job = Job;
        uint probe = Jobs.Probe(job);
        if (probe == 0 || p == null || p.IsDead || client.IsPvP || p.Address == 0) return default;
        // Before target checks, dance steps and every job-specific decision.
        foreach (var effect in p.StatusList)
        {
            silenced |= Guidance.SpellSilence(effect.StatusId);
            var row = effect.GameData.ValueNullable;
            var reason = Guidance.Incapacitation(effect.StatusId, row?.StatusCategory == 2, row?.LockActions == true);
            if (reason == "Actions disabled" && row is { } locked)
            {
                var name = locked.Name.ExtractText();
                if (name.Length != 0) reason = name;
            }
            if (reason.Length == 0) continue;
            Incapacitated = true;
            Pause = $"Paused · {reason} ({effect.StatusId})";
            return default;
        }
        var am = ActionManager.Instance();
        if (am == null) return default;
        int level = player.EffectiveLevel;
        if (level > 0 && t != null && t.IsTargetable && !t.IsDead && t.Address != 0 &&
            (ActionManager.CanUseActionOnTarget(probe, (GameObject*)t.Address) ||
             job == JobId.RedMage && !p.IsCasting && (p.StatusFlags & StatusFlags.InCombat) == 0 &&
             am->GetAdjustedActionId(probe) is 7524 or 37004 &&
             ActionManager.CanUseActionOnTarget(am->GetAdjustedActionId(probe), (GameObject*)t.Address)))
            ReportTarget = t.GameObjectId;
        if (diagnostics)
            Resources = $"Cast {(p.IsCasting ? p.CastActionId.ToString() : "inactive")} · Lv{level} {(aoe ? "AoE" : "ST")} MP {p.CurrentMp} · combo {am->Combo.Action} {am->Combo.Timer:F1}s · GCD {RecastLeft(am,am->GetAdjustedActionId(probe)):F2}s";
        // Only a dance already in progress can bypass the hostile target gate.
        if (job == JobId.Dancer && gauges.Get<DNCGauge>() is { IsDancing: true } dance)
        {
            bool technical = am->GetAdjustedActionId(15998) is 16004 or >= 16193 and <= 16196;
            foreach (var status in p.StatusList)
            {
                if (status.StatusId == 1827) return IntentionalPause();
                if (status.StatusId == 1819) technical = true;
            }
            dancing = true;
            return new Dancer(level, aoe, 0, 0, 0)
            {
                Dancing = true, Technical = technical,
                Step = dance.CompletedSteps >= (technical ? 4 : 2) ? 0u : (uint)dance.NextStep
            }.Decide();
        }
        Pause = "No valid enemy";
        if (t == null || ReportTarget == 0) return default;
        Pause = "No recommendation";
        var enemy = (GameObject*)t.Address;
        bool skipTool = skipped.Count != 0;
        bool combat = (p.StatusFlags & StatusFlags.InCombat) != 0;
        float Remaining(uint id) => RecastLeft(am, id);
        var preview = CastLookahead.Read(p.IsCasting, p.CastActionId, p.CurrentCastTime,
            p.TotalCastTime, p.CastTargetObjectId == t.GameObjectId);
        nextGlobal = NextGlobal.Read(am->GetRecastGroup((int)ActionType.Action, probe),
            am->GetRecastTime(ActionType.Action, probe), Remaining(probe), p.IsCasting, preview);
        if (diagnostics && nextGlobal.Delay > 0) Resources += $" · next in {nextGlobal.Delay:F2}s";
        uint liveCombo = nextGlobal.Combo(am->Combo.Action, am->Combo.Timer);
        if (job != JobId.RedMage)
        {
            bool ByNext(uint id) => nextGlobal.Ready(Remaining(id));
            bool weave = combat && !p.IsCasting && Remaining(am->GetAdjustedActionId(probe)) >= .55f;
            bool Ready(uint id) => am->GetActionStatus(ActionType.Action, am->GetAdjustedActionId(id)) == 0;
            bool Has(uint id, bool atNext = false)
            {
                foreach (var status in p.StatusList)
                    if (status.StatusId == id) return !atNext || nextGlobal.Lasts(status.RemainingTime);
                return false;
            }

            bool Active(uint id) => Has(id, true);

            float OwnEffect(uint id, uint upgrade = 0)
            {
                if (t is Dalamud.Game.ClientState.Objects.Types.IBattleChara target)
                    foreach (var s in target.StatusList)
                        if (s.SourceId == p.EntityId && (s.StatusId == id || s.StatusId == upgrade))
                            return nextGlobal.After(s.RemainingTime);
                return 0;
            }
            uint combo = Jobs.Button(liveCombo);
            bool CanWeave(uint id) => weave && Ready(id);
            if (job is JobId.WhiteMage or JobId.Scholar or JobId.Astrologian or JobId.Sage)
            {
                float duration = 0;
                if (t is Dalamud.Game.ClientState.Objects.Types.IBattleChara healerTarget)
                    foreach (var effect in healerTarget.StatusList)
                        if (Healer.IsDot(job, effect.StatusId, effect.SourceId, p.EntityId))
                            duration = System.Math.Max(duration, effect.RemainingTime);

                var healer = new Healer(level, aoe, nextGlobal.DotAtNext(job, preview, duration),
                    level >= 14 && p.CurrentMp <= 7000 && CanWeave(7562) ? 7562u : 0,
                    System.Numerics.Vector3.Distance(p.Position, t.Position) - t.HitboxRadius);
                if (job == JobId.WhiteMage)
                    return healer.WhiteMage(gauges.Get<WHMGauge>().BloodLily >= 3, Active(3879),
                        CanWeave(136), CanWeave(3571));
                if (job == JobId.Scholar)
                    return healer.Scholar(Has(3882) && CanWeave(37012), !Has(3882) && CanWeave(7436),
                        gauges.Get<SCHGauge>().Aetherflow == 0 && CanWeave(166));
                if (job == JobId.Astrologian)
                {
                    if (Has(848) || Has(2283)) return IntentionalPause();
                    return healer.Astrologian(Has(3893) && CanWeave(37029), !Has(3893) && CanWeave(16552),
                        am->GetAdjustedActionId(37022) == 7444 && CanWeave(7444));
                }

                var sage = gauges.Get<SGEGauge>();
                if (diagnostics) Resources += $"\nEukrasia {sage.Eukrasia} sting {sage.Addersting} gall {sage.Addersgall}";
                uint phlegma = am->GetAdjustedActionId(24289);
                bool close = !skipTool && level >= 26 && (am->GetCurrentCharges(phlegma) > 0 || ByNext(phlegma)) &&
                    ActionManager.GetActionInRangeOrLoS(phlegma, (GameObject*)p.Address, enemy) == 0;
                var result = healer.Sage(sage.Eukrasia, close, sage.Addersting > 0, CanWeave(37033));
                return sage.Eukrasia && result == default ? IntentionalPause() : result;
            }

            var tank = new Tank(level, aoe, combo);
            if (job == JobId.Paladin)
            {
                if (Has(1175)) return IntentionalPause(); // Do not break Passage of Arms.
                bool blades = Active(3019) || am->GetAdjustedActionId(16459) is >= 25748 and <= 25750;
                uint skill = Has(3831) && CanWeave(36922) ? 36922u :
                    CanWeave(20) ? 20u : CanWeave(7383) ? 7383u :
                    tank.SpiritsOrCircle(CanWeave(29), CanWeave(23));
                return tank.Paladin(p.CurrentMp, blades, Active(3847), Active(2673) || Active(1368),
                    Active(1902) || Active(3827) || Active(3828), skill);
            }
            if (job == JobId.Warrior)
            {
                var beast = gauges.Get<WARGauge>().BeastGauge;
                float tempest = 0;
                foreach (var s in p.StatusList)
                    if (s.StatusId == 2677) tempest = s.RemainingTime;
                bool chaos = Has(1897), release = Has(1177);
                uint strike = aoe && level >= 86 ? 25752u : 7387u;
                uint skill = CanWeave(38) && (level < 50 || tempest > 0 || Has(3901)) ? 38u :
                    beast <= 50 && !chaos && !release && CanWeave(52) ? 52u :
                    CanWeave(strike) ? strike : 0;
                return tank.Warrior(beast, nextGlobal.After(tempest), Active(1177), Active(1897), Active(3834), skill);
            }
            if (job == JobId.DarkKnight)
            {
                var drk = gauges.Get<DRKGauge>();
                uint edge = tank.Darkness(p.CurrentMp, drk.HasDarkArts);
                uint drain = aoe || level < 60 ? 3641u : 3643u;
                uint skill = edge != 0 && CanWeave(edge) ? edge :
                    CanWeave(3625) ? 3625u : !Has(3837) && CanWeave(16472) ? 16472u :
                    CanWeave(25757) ? 25757u : CanWeave(drain) ? drain :
                    CanWeave(3639) ? 3639u : 0;
                return tank.DarkKnight(drk.Blood, Active(1972) || Active(3836) ||
                    am->GetAdjustedActionId(7392) is >= 36928 and <= 36930, Has(3837), skill);
            }
            if (job == JobId.Gunbreaker)
            {
                int ammo = gauges.Get<GNBGauge>().Ammo;
                zoneAdjusted = am->GetAdjustedActionId(16144);
                uint zoneStatus = weave ? am->GetActionStatus(ActionType.Action, Tank.ZoneAction(level)) : uint.MaxValue;
                uint fang = am->GetAdjustedActionId(16146);
                uint chain = fang is 16147 or 16150 ? fang : am->GetAdjustedActionId(36937);
                if (diagnostics && level >= 60 && fang != 0)
                    Resources += $"\nAmmo {ammo} chain {chain} Fang {fang} charges {am->GetCurrentCharges(16146)} left {Remaining(16146):F2}s status {am->GetActionStatus(ActionType.Action, fang, 0xE000_0000, true, false)}";
                uint skill = level >= 70 && am->GetAdjustedActionId(16155) != 16155 && Ready(16155) ? 16155u :
                    CanWeave(16138) ? 16138u : ammo == 0 && !Has(3840) && CanWeave(16164) ? 16164u :
                    tank.ZoneOrBowShock(weave && zoneStatus == 0, CanWeave(16159));
                if (weave)
                    ZoneTrace = $"Zone {Tank.ZoneAction(level)} (adjusted {zoneAdjusted}) · status {zoneStatus} · pick {skill}";
                return tank.Gunbreaker(ammo, chain, Has(3840), Active(3886),
                    !skipped.Contains(16146) && level >= 60 && ByNext(16146), !skipped.Contains(25760) && level >= 90 && ByNext(25760), skill);
            }

            if (job is JobId.Monk or JobId.Dragoon or JobId.Ninja or JobId.Samurai or JobId.Reaper or JobId.Viper)
            {
                float Buff(uint id)
                {
                    foreach (var s in p.StatusList)
                        if (s.StatusId == id) return nextGlobal.After(s.RemainingTime);
                    return 0;
                }
                var melee = new Melee(level, aoe, combo);
                if (job == JobId.Monk)
                {
                    var gmn = gauges.Get<MNKGauge>();
                    uint chakra = aoe && level >= 40 ? 36941u : 36940u;
                    uint skill = gmn.Chakra >= 5 && CanWeave(chakra) ? chakra :
                        CanWeave(7395) ? 7395u : CanWeave(7396) ? 7396u : CanWeave(25766) ? 25766u : 0;
                    return melee.Monk(Active(108), Active(109), gmn.OpoOpoFury, gmn.RaptorFury, gmn.CoeurlFury,
                        am->GetAdjustedActionId(25764) != 25764, skill, Active(3842), Active(3843));
                }
                if (job == JobId.Dragoon)
                {
                    uint skill = melee.DiveFollowUp(Has(3845), Has(3846)) is > 0 and var dive && CanWeave(dive) ? dive :
                        Has(1243) && CanWeave(7399) ? 7399u : Has(3844) && CanWeave(7400) ? 7400u :
                        CanWeave(85) ? 85u : CanWeave(3557) ? 3557u : CanWeave(3555) ? 3555u :
                        CanWeave(25773) ? 25773u : CanWeave(92) ? 92u : 0;
                    return melee.Dragoon(Buff(Melee.PowerSurge), OwnEffect(118, 2719), skill);
                }
                if (job == JobId.Ninja)
                {
                    var nin = gauges.Get<NINGauge>();
                    uint spender = aoe || level < 68 ? 7401u : 7402u;
                    uint skill = CanWeave(2258) ? 2258u : CanWeave(2248) ? 2248u :
                        CanWeave(2246) ? 2246u :
                        melee.CanBunshin(nin.Ninki, Has(2723)) && CanWeave(16493) ? 16493u : nin.Ninki >= 50 && CanWeave(spender) ? spender : 0;
                    bool signs = Has(496) || Has(1186);
                    if (signs) return IntentionalPause();
                    return melee.Ninja(nin.Kazematoi, signs, Active(2690), Active(2723), skill);
                }
                if (job == JobId.Samurai)
                {
                    var sam = gauges.Get<SAMGauge>();
                    uint spender = aoe && level >= 62 ? 7491u : 7490u;
                    uint major = aoe || level < 72 ? 7496u : 16481u;
                    uint skill = melee.SamuraiBurst(sam.Kenki, Has(3855), Has(2959)) is > 0 and var burst && CanWeave(burst) ? burst :
                        sam.MeditationStacks >= 3 && CanWeave(16487) ? 16487u :
                        Has(3855) ? 0u :
                        sam.Kenki >= 25 && CanWeave(major) ? major :
                        sam.Kenki >= 25 && CanWeave(spender) ? spender : 0;
                    bool repeat = am->GetAdjustedActionId(16483) is 16485 or 16486 or 36967 or 36968;
                    // Iaijutsu spends all Sen. Let the client confirm transformed repeat buttons.
                    bool spent = preview.SpendsSen;
                    return (melee with { FastBuffMissing = !Active(1299) }).Samurai(!spent && sam.HasGetsu,
                        !spent && sam.HasKa, !spent && sam.HasSetsu, Active(1233), OwnEffect(1228), repeat, skill, Has(2959),
                        am->GetAdjustedActionId(25781) == 25782);
                }
                if (job == JobId.Reaper)
                {
                    var rpr = gauges.Get<RPRGauge>();
                    bool reaver = Has(2587) || Has(3858);
                    uint spender = aoe && level >= 55 ? 24392u : 24389u;
                    uint tool = aoe && level >= 65 ? 24381u : 24380u;
                    uint skill = Has(3857) && CanWeave(36969) ? 36969u :
                        rpr.VoidShroud >= 2 && CanWeave(spender) ? spender :
                        reaver || rpr.LemureShroud > 0 ? 0u : CanWeave(24405) ? 24405u :
                        Melee.CanEnshroud(rpr.Shroud, Has(3905)) && CanWeave(24394) ? 24394u :
                        rpr.Soul >= 50 && CanWeave(24393) ? 24393u :
                        rpr.Soul >= 50 && CanWeave(spender) ? spender : 0;
                    return melee.Reaper(OwnEffect(2586), Active(2587) || Active(3858), Active(2589),
                        preview.LemureAtCompletion(rpr.LemureShroud), Active(2591),
                        !skipTool && level >= 60 && rpr.Soul <= 50 && (am->GetCurrentCharges(tool) > 0 || ByNext(tool)),
                        Active(3860), skill, level >= 88 && Has(2592) &&
                        am->GetActionStatus(ActionType.Action, 24385, 0xE000_0000, false, false) == 0);
                }
                var vpr = gauges.Get<VPRGauge>();
                if (diagnostics) Resources += $"\nTribute {vpr.AnguineTribute} dread {vpr.DreadCombo} coils {vpr.RattlingCoilStacks} offering {vpr.SerpentOffering}";
                uint first = am->GetAdjustedActionId(aoe && level >= 25 ? 34614u : 34606u);
                bool swift = Active(3647) || Active(3648) || (!Active(3645) && !Active(3646) && Buff(3669) < Buff(3668));
                bool bane = first == 34618 ? Active(3650) : first == 34610 ? Active(3646) : Active(3648);
                uint follow = CanWeave(35920) ? 35920u : CanWeave(35921) ? 35921u :
                    CanWeave(35922) ? 35922u : CanWeave(34647) ? 34647u : 0;
                uint viceAction = aoe && level >= 70 ? 34623u : 34620u;
                bool reaving = Active(3772);
                viperCombo = melee.ViperFallback(first, reaving, swift, bane, vpr.AnguineTribute, (int)vpr.DreadCombo);
                return melee.Viper(first, reaving, swift, bane, vpr.AnguineTribute,
                    vpr.SerpentOffering >= 50 || Active(3671), vpr.RattlingCoilStacks >= 2, follow,
                    (int)vpr.DreadCombo, level >= 65 && (am->GetCurrentCharges(viceAction) > 0 || ByNext(viceAction)));
            }

            if (job == JobId.Dancer)
            {
                var dnc = gauges.Get<DNCGauge>();
                if (diagnostics) Resources += $"\nEsprit {dnc.Esprit} feathers {dnc.Feathers} Tillana {Has(2698)}";
                bool improvising = Has(1827);
                if (improvising) return IntentionalPause();
                return new Dancer(level, aoe, combo, dnc.Esprit, dnc.Feathers)
                {
                    StandardReady = !skipped.Contains(15997) && ByNext(15997),
                    TechnicalReady = ByNext(15998),
                    Improvising = improvising,
                    Symmetry = Has(2693) || Has(3017), Flow = Has(2694) || Has(3018),
                    LastDance = Active(3867), Starfall = Active(2700), Tillana = Active(2698), Dawn = Active(3869),
                    Fan3 = Has(1820) && CanWeave(16009), Fan4 = Has(2699) && CanWeave(25791),
                    Fan = dnc.Feathers > 0 && CanWeave(aoe && level >= 50 ? 16008u : 16007u),
                    Flourish = CanWeave(16013), Devilment = CanWeave(16011)
                }.Decide(skipped.Contains(15998));
            }

            if (job == JobId.Bard)
            {
                var brd = gauges.Get<BRDGauge>();
                float venom = 0, wind = 0;
                if ((!aoe || level < 18) && t is Dalamud.Game.ClientState.Objects.Types.IBattleChara foe)
                    foreach (var effect in foe.StatusList)
                    {
                        if (effect.SourceId != p.EntityId) continue;
                        if (effect.StatusId is 124 or 1200) venom = nextGlobal.After(effect.RemainingTime);
                        if (effect.StatusId is 129 or 1201) wind = nextGlobal.After(effect.RemainingTime);
                    }
                bool end = brd.SongTimer <= 2500;
                return new Bard(level, aoe, venom, wind, brd.SoulVoice)
                {
                    Proc = Active(3861) || Active(122) || Active(128), Blast = Active(2692),
                    Encore = Active(3863), Resonant = Active(3862),
                    SongEnding = end, Minuet = end && CanWeave(3559), Ballad = end && CanWeave(114),
                    Paeon = end && CanWeave(116),
                    Pitch = (brd.Repertoire >= 3 || end && brd.Repertoire > 0) && CanWeave(7404),
                    Raging = CanWeave(101), BattleVoice = CanWeave(118), Finale = CanWeave(25785),
                    Barrage = CanWeave(107), Empyreal = CanWeave(3558), Sidewinder = CanWeave(3562),
                    Bloodletter = CanWeave(aoe && level >= 45 ? 117u : 110u)
                }.Decide();
            }

            if (job == JobId.Machinist)
            {
                var mch = gauges.Get<MCHGauge>();
                if (diagnostics) Resources += $"\nHeat {mch.Heat} battery {mch.Battery} Excavator {Has(3865)} Reassemble {Has(851)}";
                if (Has(1205)) return IntentionalPause(); // Do not suggest breaking Flamethrower.
                uint tool = aoe && level >= 72 ? 16499u : 16498u;
                return new Machinist(level, aoe, combo, mch.Heat, mch.Battery)
                {
                    Overheated = mch.IsOverheated, FreeHeat = Has(3864),
                    BioblasterRemaining = tool == 16499 ? OwnEffect(1866) : 0,
                    ToolCapped = level >= 94 && am->GetCurrentCharges(tool) >= 2,
                    Drill = !skipped.Contains(tool) && level >= 58 && (am->GetCurrentCharges(tool) > 0 || ByNext(tool)),
                    Anchor = !skipped.Contains(2872) && ByNext(am->GetAdjustedActionId(2872)),
                    Saw = ByNext(25788), Excavator = Active(3865), FullMetal = Active(3866),
                    Reassemble = !Has(851) && CanWeave(2876),
                    Robot = !mch.IsRobotActive && CanWeave(2864),
                    Wildfire = am->GetAdjustedActionId(2878) == 2878 && CanWeave(2878),
                    Stabilizer = !Has(3866) && CanWeave(7414), Hypercharge = CanWeave(17209),
                    Gauss = CanWeave(2874), Ricochet = CanWeave(2890)
                }.Decide(skipped.Contains(25788));
            }

            if (job == JobId.BlackMage)
            {
                var blm = gauges.Get<BLMGauge>();
                bool thunder = Active(3870);
                if (thunder && t is Dalamud.Game.ClientState.Objects.Types.IBattleChara target)
                    foreach (var dot in target.StatusList)
                        if (dot.SourceId == p.EntityId && (dot.StatusId is 161 or 162 or 163 or 1210 or 3871 or 3872) && dot.RemainingTime > 3 + nextGlobal.Delay)
                            thunder = false;
                return new BlackMage(level, aoe, p.CurrentMp, blm.InAstralFire, blm.InUmbralIce,
                    preview.HeartsAtCompletion(level, blm.UmbralHearts))
                {
                    Thunder = thunder, Paradox = blm.IsParadoxActive, Firestarter = Active(165),
                    Star = blm.AstralSoulStacks >= 6, Polyglot = blm.PolyglotStacks > 0,
                    TransposeReady = !p.IsCasting && Ready(149),
                    Manafont = combat && !p.IsCasting && Ready(158), Amplifier = weave && Ready(25796),
                    LeyLines = weave && !Has(737) && am->GetAdjustedActionId(3573) == 3573 && Ready(3573)
                }.Decide();
            }

            if (job == JobId.Summoner)
            {
                var smn = gauges.Get<SMNGauge>();
                uint flow = am->GetAdjustedActionId(25822);
                bool trance = am->GetAdjustedActionId(163) is 25820 or 16514 or 36994 ||
                    (level < 58 && Remaining(25800) > 0 && am->GetRecastTimeElapsed(ActionType.Action, 25800) < 15);
                return new Summoner(level, aoe)
                {
                    Trance = trance, Pet = preview.PetAtCompletion(buddies.PetBuddy != null || smn.SummonTimerRemaining > 0),
                    Charge = !skipped.Contains(25800) && (combat || level >= 70) && ByNext(am->GetAdjustedActionId(25800)),
                    Ruby = smn.IsIfritReady, Topaz = smn.IsTitanReady, Emerald = smn.IsGarudaReady,
                    Attuned = smn.AttunementCount > 0, Further = Active(2701) || Active(1212) || Active(4399),
                    Stacks = smn.HasAetherflowStacks,
                    Drain = weave && Ready(aoe && level >= 52 ? 16510u : 16508u),
                    Spend = weave && Ready(aoe && level >= 40 ? 3578u : 181u),
                    Flash = weave && Has(3873) && Ready(36991),
                    Searing = weave && !Has(3873) && Ready(25801), Enkindle = weave && trance && Ready(7429),
                    FlowAbility = weave && (flow is 3582 or 36996 or 25836) && Ready(25822),
                    FlowSpell = flow is 25835 or 25837 or 25885
                }.Decide();
            }

            if (job != JobId.Pictomancer) return default;
            var pct = gauges.Get<PCTGauge>();
            if (diagnostics) Resources += $"\nPaint {pct.Paint} black {Has(3691)} palette {pct.PalleteGauge} canvases C/W/L {pct.CreatureMotifDrawn}/{pct.WeaponMotifDrawn}/{pct.LandscapeMotifDrawn}";
            painter = new Pictomancer(level, aoe)
            {
                Creature = pct.CreatureMotifDrawn, Weapon = pct.WeaponMotifDrawn, Landscape = pct.LandscapeMotifDrawn,
                Portrait = weave && (pct.MooglePortraitReady || pct.MadeenPortraitReady) && Ready(34676),
                Living = weave && Ready(35347), Steel = weave && Ready(35348), Scenic = weave && Ready(35349),
                Hammer = Active(3680), Subtractive = Active(3674),
                Palette = weave && (pct.PalleteGauge >= 50 || Has(3690)) && Ready(34683),
                BlackPaint = pct.Paint > 0 && Has(3691),
                Paint = Pictomancer.UseWhitePaint(level, pct.Paint),
                Rainbow = Active(3679), Prism = Active(3681)
            };
            painter = preview.After(painter);
            return painter.Decide();
        }

        var g = gauges.Get<RDMGauge>();
        if (diagnostics) Resources += $"\nMana {g.BlackMana}/{g.WhiteMana} stacks {g.ManaStacks}";
        bool instant = false, accel = false, buff = false, sword = false;
        float fire = 0, stone = 0, vice = 0, pre = 0, grand = 0;
        foreach (var s in p.StatusList)
        {
            switch (s.StatusId)
            {
                case 1249 or 167: instant = true; break;
                case 1238: accel = true; break;
                case 1234: fire = nextGlobal.After(s.RemainingTime); break;
                case 1235: stone = nextGlobal.After(s.RemainingTime); break;
                case 3875: sword = true; break;
                case 1239: buff = true; break;
                case 3876: vice = s.RemainingTime; break;
                case 3878: pre = s.RemainingTime; break;
                case 3877: grand = s.RemainingTime; break;
            }
        }
        var state = new Rotation(level, g.BlackMana, g.WhiteMana, instant, fire > 0, stone > 0,
            false,
            sword, liveCombo,
            am->GetAdjustedActionId(7503), am->GetAdjustedActionId(7505), am->GetAdjustedActionId(7507),
            level >= 45 && Remaining(7517) == 0, level >= 56 && Remaining(7519) == 0)
        {
            Aoe = aoe, MoulinetRange = level >= 52 && ActionManager.GetActionInRangeOrLoS(am->GetAdjustedActionId(7513), (GameObject*)p.Address, enemy) == 0,
            Combat = combat, Pull = !combat && !p.IsCasting,
            Weave = !p.IsCasting && Remaining(7503) >= 0.65f,
            Buffed = buff, Accelerated = accel, FireTime = fire, StoneTime = stone,
            Vice = vice, Prefulgence = pre, GrandTime = grand,
            Swift = level >= 18 && Remaining(7561) == 0,
            Engagement = level >= 40 && am->GetCurrentCharges(16527) > 0 &&
                ActionManager.GetActionInRangeOrLoS(16527, (GameObject*)p.Address, enemy) == 0,
            Charges = level >= 50 ? (int)am->GetCurrentCharges(7518) : 0,
            EmboldenIn = level >= 58 ? Remaining(7520) : float.PositiveInfinity,
            ManaficationIn = level >= 60 ? Remaining(7521) : float.PositiveInfinity
        };
        state = state with { InRange = ActionManager.GetActionInRangeOrLoS(
            am->GetAdjustedActionId(state.NextStrike), (GameObject*)p.Address, enemy) == 0 };
        return (p.IsCasting && p.CastTargetObjectId == t.GameObjectId ? state.Preview(p.CastActionId) : state).Decide();
    }
}
