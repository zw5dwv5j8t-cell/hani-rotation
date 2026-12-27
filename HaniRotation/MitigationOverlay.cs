using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaniRotation;

internal sealed class MitigationOverlay(IObjectTable objects, ITargetManager targets, IJobGauges gauges,
    IClientState client, IPlayerState player, IDataManager data, Configuration config)
{
    private long nextScan;
    private uint caster, cast, lastButton;
    private float lastLeft;
    private bool spent;

    public unsafe (uint Action, bool Urgent, uint Requested, bool Incoming) Read(JobId job, bool emergencyShield)
    {
        if (!config.MitigationEnabled || job == JobId.None || client.IsPvP ||
            objects.LocalPlayer is not { IsDead: false } me || (me.StatusFlags & StatusFlags.InCombat) == 0)
        { caster = 0; return default; }
        var am = ActionManager.Instance();
        if (am == null) return default;
        long now = Environment.TickCount64;
        if (now >= nextScan || now < nextScan - 100)
        {
            nextScan = now + 100;
            float earliest = float.MaxValue;
            uint found = 0;
            foreach (var obj in objects.CharacterManagerObjects)
            {
                if (obj is not IBattleChara npc || npc.ObjectKind != ObjectKind.BattleNpc ||
                    !npc.IsCasting || npc.IsDead || npc.CastActionType != (byte)ActionType.Action ||
                    Vector3.DistanceSquared(me.Position, npc.Position) > 10000) continue;
                float remaining = npc.TotalCastTime - npc.CurrentCastTime;
                if (remaining < earliest && Mitigation.Window(npc.CastActionId, remaining, config))
                { found = npc.EntityId; earliest = remaining; }
            }
            if (found != caster) { caster = found; cast = 0; }
        }
        if (caster == 0 || objects.SearchByEntityId(caster) is not IBattleChara boss || !boss.IsCasting || boss.IsDead)
        { cast = 0; return default; }
        float left = boss.TotalCastTime - boss.CurrentCastTime;
        if (!Mitigation.Window(boss.CastActionId, left, config)) { cast = 0; return default; }
        if (cast != boss.CastActionId || left > lastLeft + .3f)
        { cast = boss.CastActionId; lastButton = 0; spent = false; }
        lastLeft = left;

        bool Has(IBattleChara actor, uint id, float duration)
        {
            foreach (var s in actor.StatusList)
                if (s.StatusId == id && s.RemainingTime > duration) return true;
            return false;
        }
        bool Ready(uint id)
        {
            if (id == 16559 && player.EffectiveLevel < 100 && (!config.PreShield || left < 3.2f || me.CurrentMp < 1000)) return false;
            if (id == 24290 && me.CurrentMp < 900) return false;
            bool hostile = id is 7549 or 7560;
            if (Mitigation.Enemy(id) && !boss.IsTargetable) return false;
            if (id == 7535 && Vector3.Distance(me.Position, boss.Position) - boss.HitboxRadius > 5) return false;
            if (hostile && (boss.Address == 0 || me.Address == 0 ||
                ActionManager.GetActionInRangeOrLoS(id, (GameObject*)me.Address, (GameObject*)boss.Address) != 0)) return false;
            uint adjusted = am->GetAdjustedActionId(id);
            if (id == 24286 && adjusted is not (24292 or 37034)) return false;
            if (Mitigation.Gcd(id))
            {
                float wait = am->IsRecastTimerActive(ActionType.Action, adjusted)
                    ? Math.Max(0, am->GetRecastTime(ActionType.Action, adjusted) -
                        am->GetRecastTimeElapsed(ActionType.Action, adjusted)) : 0;
                float duration = id == 24290 ? 1 : ActionManager.GetAdjustedCastTime(ActionType.Action, adjusted) / 1000f;
                if (wait + duration + .35f >= left || (me.IsCasting && me.CastActionId == adjusted)) return false;
            }
            return am->GetActionStatus(ActionType.Action, adjusted, hostile ? boss.EntityId : me.EntityId,
                !Mitigation.Gcd(id), false) == 0;
        }
        // Do not spend a second cooldown as soon as the first becomes unavailable.
        if (lastButton != 0 && !Mitigation.Gcd(lastButton) && lastButton != 16559 &&
            am->IsRecastTimerActive(ActionType.Action, lastButton)) spent = true;
        bool primed = job == JobId.Sage && gauges.Get<SGEGauge>().Eukrasia;
        uint button = spent ? 0 : Mitigation.Pick(job, left, config, Ready, id => Has(boss, id, left),
            id => Has(me, id, id is 3881 or 3895 or 1892 ? 0 : left), primed);
        // Keep the incoming cast warning, but don't suggest a second use of Eukrasia.
        button = Heal.ResolveWarning(button, emergencyShield);
        if (button != 0) lastButton = button;
        bool retarget = button is 7549 or 7560 && targets.Target?.EntityId != boss.EntityId;
        if (config.ShowIncoming)
        {
            var sheet = data.GetExcelSheet<Lumina.Excel.Sheets.Action>();
            string Name(uint id) => sheet.TryGetRow(id, out var row) ? row.Name.ExtractText() : $"#{id}";
            string label = $"{Name(cast)}  {left:F1}s";
            if (button != 0) label += $"   {Name(am->GetAdjustedActionId(button))}";
            if (retarget) label += $"   Target {boss.Name.TextValue}";
            var viewport = ImGui.GetMainViewport();
            var size = ImGui.CalcTextSize(label);
            var pos = viewport.Pos + new Vector2((viewport.Size.X - size.X) / 2, viewport.Size.Y * .65f);
            var draw = ImGui.GetForegroundDrawList();
            draw.AddRectFilled(pos - new Vector2(8, 4), pos + size + new Vector2(8, 4), 0xE6101010, 5);
            draw.AddText(pos, ImGui.ColorConvertFloat4ToU32(config.MitigationColor), label);
        }
        return (retarget ? 0 : button, config.ExtraGlow, button, config.ShowIncoming);
    }
}
