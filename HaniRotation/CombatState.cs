using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaniRotation;

internal sealed class CombatState(IObjectTable objects, ITargetManager targets, IJobGauges gauges, IClientState client, IPlayerState player)
{
    public unsafe Guidance Read(bool aoe)
    {
        var p = objects.LocalPlayer;
        var t = targets.Target;
        if (!player.IsLoaded || p == null || p.ClassJob.RowId != 35 || p.IsDead || client.IsPvP ||
            t == null || !t.IsTargetable || t.IsDead || t.Address == 0 || p.Address == 0) return default;
        var am = ActionManager.Instance();
        var enemy = (GameObject*)t.Address;
        if (am == null || !ActionManager.CanUseActionOnTarget(7503, enemy)) return default;
        var g = gauges.Get<RDMGauge>();
        int level = player.EffectiveLevel;
        bool combat = (p.StatusFlags & StatusFlags.InCombat) != 0;
        bool instant = false, accel = false, buff = false, sword = false;
        float fire = 0, stone = 0, vice = 0, pre = 0, grand = 0;
        foreach (var s in p.StatusList)
        {
            switch (s.StatusId)
            {
                case 1249 or 167: instant = true; break;
                case 1238: accel = true; break;
                case 1234: fire = s.RemainingTime; break;
                case 1235: stone = s.RemainingTime; break;
                case 3875: sword = true; break;
                case 1239: buff = true; break;
                case 3876: vice = s.RemainingTime; break;
                case 3878: pre = s.RemainingTime; break;
                case 3877: grand = s.RemainingTime; break;
            }
        }
        float Remaining(uint id) => am->IsRecastTimerActive(ActionType.Action, id)
            ? System.Math.Max(0, am->GetRecastTime(ActionType.Action, id) - am->GetRecastTimeElapsed(ActionType.Action, id)) : 0;
        var state = new Rotation(level, g.BlackMana, g.WhiteMana, instant, fire > 0, stone > 0,
            ActionManager.GetActionInRangeOrLoS(7504, (GameObject*)p.Address, enemy) == 0,
            sword, am->Combo.Timer > 0 ? am->Combo.Action : 0,
            am->GetAdjustedActionId(7503), am->GetAdjustedActionId(7505), am->GetAdjustedActionId(7507),
            level >= 45 && Remaining(7517) == 0, level >= 56 && Remaining(7519) == 0)
        {
            Aoe = aoe, MoulinetRange = level >= 52 && ActionManager.GetActionInRangeOrLoS(7513, (GameObject*)p.Address, enemy) == 0,
            Combat = combat, Pull = !combat && !p.IsCasting,
            Weave = !p.IsCasting && Remaining(7503) >= 0.65f,
            Buffed = buff, Accelerated = accel, FireTime = fire, StoneTime = stone,
            Vice = vice, Prefulgence = pre, GrandTime = grand,
            Swift = level >= 18 && Remaining(7561) == 0,
            Engagement = level >= 40 && am->GetCurrentCharges(16527) > 0,
            Charges = level >= 50 ? (int)am->GetCurrentCharges(7518) : 0,
            EmboldenIn = level >= 58 ? Remaining(7520) : float.PositiveInfinity,
            ManaficationIn = level >= 60 ? Remaining(7521) : float.PositiveInfinity
        };
        return (p.IsCasting ? state.Preview(p.CastActionId) : state).Decide();
    }
}
