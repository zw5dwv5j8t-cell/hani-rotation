using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaniRotation;

internal sealed class CombatState(IObjectTable objects, ITargetManager targets, IJobGauges gauges, IClientState client)
{
    public unsafe Guidance Read()
    {
        var p = objects.LocalPlayer;
        var t = targets.Target;
        if (p == null || p.ClassJob.RowId != 35 || p.IsDead || client.IsPvP ||
            t == null || !t.IsTargetable || t.IsDead || t.Address == 0 || p.Address == 0) return default;
        var am = ActionManager.Instance();
        var enemy = (GameObject*)t.Address;
        if (am == null || !ActionManager.CanUseActionOnTarget(7503, enemy)) return default;
        var g = gauges.Get<RDMGauge>();
        bool instant = p.IsCasting && Rotation.Button(p.CastActionId) is 7503 or 7510 or 7511 or 7505 or 7507;
        bool fire = false, stone = false, sword = false;
        foreach (var s in p.StatusList)
        {
            switch (s.StatusId)
            {
                case 1249 or 167 or 1238: instant = true; break;
                case 1234: fire = true; break;
                case 1235: stone = true; break;
                case 3875: sword = true; break;
            }
        }
        return new Rotation(p.Level, g.BlackMana, g.WhiteMana, instant, fire, stone,
            ActionManager.GetActionInRangeOrLoS(7504, (GameObject*)p.Address, enemy) == 0,
            sword, am->Combo.Timer > 0 ? am->Combo.Action : 0,
            am->GetAdjustedActionId(7503), am->GetAdjustedActionId(7505), am->GetAdjustedActionId(7507),
            !am->IsRecastTimerActive(ActionType.Action, 7517),
            !am->IsRecastTimerActive(ActionType.Action, 7519)).Decide();
    }
}
