using System;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using static HaniRotation.RedMagePvp;

namespace HaniRotation;

internal sealed partial class CombatState
{
    // PvP combo slots expose the actual step, including stance replacements.
    private static unsafe uint ComboAction(PvpKit kit)
    {
        var framework = Framework.Instance();
        var ui = framework == null ? null : framework->GetUIModule();
        var bars = ui == null ? null : ui->GetRaptureHotbarModule();
        if (bars == null || !bars->PvPHotbarsActive) return 0;
        for (int i=0; i<Math.Min(10,bars->Hotbars.Length); i++)
        {
            foreach (ref var slot in bars->Hotbars[i].Slots)
                if (slot.ApparentActionMode == HotbarSlotApparentActionMode.PvPCombo &&
                    kit.Basic.AsSpan().Contains(slot.ApparentActionId)) return slot.ApparentActionId;
        }
        return 0;
    }

    private unsafe Guidance ReadKit(PvpKit kit, RedMagePvp state, bool trace)
    {
        var p = objects.LocalPlayer!;
        var am = ActionManager.Instance();
        bool Self(uint id) => am->GetAdjustedActionId(id) == id &&
            am->GetActionStatus(ActionType.Action,id,p.GameObjectId) == 0;
        if (!p.IsCasting)
        {
            state.CanCleanse = state.Controlled && Self(Purify);
            state.CanGuard = state.Combat && Self(Guard);
            state.CanHeal = state.MaxHp >= state.Hp + 16000L && Self(Recuperate);
            var defense = state.Decide();
            if (defense == default && kit.UseBarrier(state) && Self(kit.Barrier))
                defense = new(kit.Barrier,0,0);
            if (defense.Primary != 0)
            {
                if (trace)
                {
                    Original = Attempt = defense;
                    Main = new(defense.Primary,defense.Primary,Availability.Ready);
                    ReportTarget = p.GameObjectId;
                }
                return defense;
            }
        }
        if (targets.Target is not IBattleChara t || t.IsDead || !t.IsTargetable || t.Address == 0) return default;
        var target = (GameObject*)t.Address;
        bool enemy = ActionManager.CanUseActionOnTarget(kit.Basic[0],target);
        foreach (var s in t.StatusList) state.EnemyGuard |= Guarded(s.StatusId);
        if (!PvpKit.AttackAllowed(enemy,state.EnemyGuard,state.Controlled,p.IsCasting,
            p.CastTargetObjectId == t.GameObjectId,p.TotalCastTime-p.CurrentCastTime)) return default;
        if (p.IsCasting && !kit.Basic.AsSpan().Contains(p.CastActionId)) return default;

        ActionCheck blocked = default, distant = default;
        ActionCheck Probe(uint[] family, bool basic = false)
        {
            uint button = family[0];
            uint id = basic && kit.Combo ? ComboAction(kit) : am->GetAdjustedActionId(button);
            // Still diagnose a missing combo slot when the starter is usable.
            if (basic && kit.Combo && id == 0) id = am->GetAdjustedActionId(button);
            if (!family.AsSpan().Contains(id) || id is 29106 or 39183 or 39209) return default;
            if (PvpKit.NeedsStillness(id) && state.Combat && !state.Stationary) return default;
            int group = am->GetRecastGroup((int)ActionType.Action,id);
            bool shared = group == 57 && basic;
            uint status = shared ? am->GetActionStatus(ActionType.Action,id,t.GameObjectId,false,false)
                : am->GetActionStatus(ActionType.Action,id,t.GameObjectId);
            if (status != 0 && !basic) return default;
            long range = ActionManager.GetActionInRangeOrLoS(id,(GameObject*)p.Address,target);
            var check = new ActionCheck(button,id,Availability.Ready,status,
                (int)(RecastLeft(am,id)*1000),group,Preview:p.IsCasting,RangeResult:range,InitialStatus:status);
            if (status == 0 && range == 0) return check;
            if (basic && range == Guidance.OutOfRange && status == 0) distant = check with { Result=Availability.Distant };
            else if (basic && range == 0 && shared) blocked = check with { Result=Availability.Blocked };
            return default;
        }

        ActionCheck First(uint[][] choices)
        {
            foreach (var family in choices)
            {
                var ready = Probe(family);
                if (ready.Adjusted != 0) return ready;
            }
            return default;
        }

        var main = p.IsCasting ? default : First(kit.Priority);
        if (main.Adjusted == 0) main = Probe(kit.Basic,true);
        if (main.Adjusted == 0 && kit.Basic[0] == 29649 && !p.IsCasting) main = Probe(PvpKit.Ice,true);
        var extra = p.IsCasting ? default : First(kit.Abilities);
        var guide = PvpKit.Select(main,extra,distant);
        if (!trace || p.IsCasting) return guide;
        Original = Attempt = guide;
        Main = main;
        Weave = extra;
        if (guide.Approach != 0) Range = distant;
        else if (main.Adjusted == 0 && blocked.Button != 0)
        {
            Main = blocked;
            Original = Attempt = new(blocked.Button,extra.Adjusted,0);
        }
        if (Attempt != default) ReportTarget = t.GameObjectId;
        return guide;
    }
}
