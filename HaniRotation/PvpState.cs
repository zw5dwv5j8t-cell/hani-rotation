using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using static HaniRotation.RedMagePvp;

namespace HaniRotation;

internal sealed partial class CombatState
{
    internal bool InPvp => client.IsPvP;
    private MotifMovement pvpMovement;

    internal unsafe Guidance ReadPvp(bool enabled, bool trace, PvpKit? kit)
    {
        ReportTarget = 0;
        Original = Attempt = default;
        FirstCheck = Main = Weave = Range = default;
        Resources = "PvP";
        Pause = "No eligible cue";
        var p = objects.LocalPlayer;
        var am = ActionManager.Instance();
        if (!InPvp || (kit == null && (!enabled || Job != JobId.RedMage)) || p == null || p.IsDead ||
            p.Address == 0 || am == null) return default;
        var snapshot = new RedMagePvp { Hp = p.CurrentHp, MaxHp = p.MaxHp, Mp = p.CurrentMp,
            Combat = InCombat, Stationary = pvpMovement.Stationary(p.Position,System.Environment.TickCount64) };
        foreach (var s in p.StatusList)
        {
            snapshot.Protected |= Guarded(s.StatusId);
            snapshot.Controlled |= Cleansable(s.StatusId);
        }

        if (snapshot.Protected) return snapshot.Decide();
        if (kit != null) return ReadKit(kit,snapshot,trace);
        var t = targets.Target as IBattleChara;
        bool enemy = t != null && !t.IsDead && t.IsTargetable && t.Address != 0 &&
            ActionManager.CanUseActionOnTarget(Jolt,(GameObject*)t.Address);
        if (enemy)
            foreach (var s in t!.StatusList) snapshot.EnemyGuard |= Guarded(s.StatusId);
        if (p.IsCasting)
        {
            if (!enemy || t == null || p.CastActionId != Jolt) return default;
            bool clear = ActionManager.GetActionInRangeOrLoS(Impact,(GameObject*)p.Address,(GameObject*)t.Address) == 0;
            // Keep speculative casts out of the report stream. Re-evaluate on every frame.
            var next = snapshot.CastPreview(p.CastActionId,p.TotalCastTime-p.CurrentCastTime,
                p.CastTargetObjectId == t.GameObjectId,clear);
            Original = Attempt = next;
            if (next.Primary != 0) Main = new(Jolt,Impact,Availability.Ready,Preview:true,RangeResult:0);
            return next;
        }
        ActionCheck spell = default;
        bool unresolved = false;
        uint Ready(uint button)
        {
            uint id = am->GetAdjustedActionId(button);
            if (button == Riposte) id = SwordStep(id,am->Combo.Timer > 0 ? am->Combo.Action : 0);
            if (Base(id) != button)
            {
                if (button == Jolt) unresolved = true;
                return 0;
            }
            bool self = id is Guard or Purify or Recuperate or Forte or Embolden;
            if (!self && !enemy) return 0;
            ulong target = self ? p.GameObjectId : t!.GameObjectId;
            bool shared = !self && PreviewGcd(id,am->GetRecastGroup((int)ActionType.Action,id));
            uint status = shared ? am->GetActionStatus(ActionType.Action,id,target,false,false)
                : am->GetActionStatus(ActionType.Action,id,target);
            if (button != Jolt && status != 0) return 0;
            long? range = self ? null : ActionManager.GetActionInRangeOrLoS(id,(GameObject*)p.Address,(GameObject*)t!.Address);
            if (button == Jolt && (status != 0 || range != 0))
            {
                float distance = System.Numerics.Vector3.Distance(p.Position,t!.Position) - t.HitboxRadius;
                float reach = ActionManager.GetActionRange(id);
                snapshot.CheckSpellRange(id,status,range,distance,reach);
                if (trace)
                    spell = new(button,id,snapshot.DistantSpell == id ? Availability.Distant : Availability.Blocked,
                        status,(int)(RecastLeft(am,id)*1000),RangeResult:range,InitialStatus:status,
                        Distance:distance,Reach:reach);
            }
            return status == 0 && range is null or 0 ? id : 0;
        }
        snapshot.CanCleanse = snapshot.Controlled && Ready(Purify) != 0;
        snapshot.CanHeal = p.MaxHp >= p.CurrentHp + 16000L && Ready(Recuperate) != 0;
        snapshot.CanGuard = snapshot.Combat && Ready(Guard) != 0;
        snapshot.Barrier = Ready(Forte);
        if (enemy && t != null)
        {
            snapshot.Finisher = t.CurrentHp <= 24000;
            snapshot.Sword = Ready(Riposte);
            snapshot.Spell = Ready(Jolt);
            snapshot.Buff = Ready(Embolden);
            snapshot.CanSilence = Ready(Resolution) != 0;
            snapshot.CanCross = snapshot.Finisher && Ready(Cross) != 0;
        }
        var guide = snapshot.Decide();
        if (!trace) return guide;
        Original = Attempt = guide;
        ActionCheck Visible(uint id) => id == 0 ? default : new(Base(id),id,Availability.Ready,
            RecastMs:(int)(RecastLeft(am,id)*1000),RangeResult:id is Guard or Purify or Recuperate or Forte or Embolden ? null : 0);
        Main = Visible(guide.Primary);
        Weave = Visible(guide.Secondary);
        if (guide.Approach != 0)
        {
            // A drawn orange cue is valid guidance. A missing slot is still diagnosable.
            Range = spell;
            ReportTarget = t!.GameObjectId;
            return guide;
        }
        if (guide != default)
            ReportTarget = enemy ? t!.GameObjectId : p.GameObjectId;
        if (enemy && guide.Primary == 0 && snapshot.ExpectSpell(spell.Adjusted) &&
            (spell.Button != 0 || (unresolved && guide == default)))
        {
            // Targets beyond the spell's actual reach are normal in PvP.
            float distance = System.Numerics.Vector3.Distance(p.Position,t!.Position) - t.HitboxRadius;
            if (distance <= ActionManager.GetActionRange(Jolt))
            {
                ReportTarget = t.GameObjectId;
                Main = spell;
                Attempt = Original = new(spell.Button,guide.Secondary,0);
            }
        }
        return guide;
    }
}
