using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Arrays;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaniRotation;

internal sealed class HealingOverlay(IGameGui gui, IObjectTable objects, IJobGauges gauges,
    IPlayerState player, IClientState client, Configuration config)
{
    public unsafe Heal ReadAndDraw()
    {
        var me = objects.LocalPlayer;
        if (client.IsPvP || me == null || me.IsDead || me.Address == 0) return default;
        var list = (AddonPartyList*)gui.GetAddonByName("_PartyList", 1).Address;
        var am = ActionManager.Instance();
        if (list == null || am == null) return default;
        var data = PartyListNumberArray.Instance();
        if (data == null) return default;

        Span<Patient> members = stackalloc Patient[15];
        int count = 0;
        for (int i = 0; i < members.Length; i++)
        {
            bool npc = i >= 8;
            int index = npc ? i - 8 : i;
            if (index >= (npc ? data->TrustCount : data->PartyListCount)) continue;
            uint id = npc ? data->TrustMembers[index].EntityId : data->PartyMembers[index].EntityId;
            if (id is 0 or 0xE0000000 || objects.SearchByEntityId(id) is not IBattleChara actor ||
                actor.IsDead || !actor.IsTargetable || actor.MaxHp == 0 || actor.CurrentHp >= actor.MaxHp) continue;
            float distance = Vector3.Distance(me.Position, actor.Position);
            if (distance > 30 || (id != me.EntityId && ActionManager.GetActionInRangeOrLoS(
                120, (GameObject*)me.Address, (GameObject*)actor.Address) != 0)) continue;
            bool tank = actor.ClassJob.RowId is 1 or 3 or 19 or 21 or 32 or 37;
            members[count++] = new(id, i, 100f * actor.CurrentHp / actor.MaxHp, tank, distance);
        }
        if (count == 0) return default;
        var heal = Healing.Choose(members[..count], config, me.EntityId, player.EffectiveLevel,
            gauges.Get<WHMGauge>().Lily > 0, Ready);
        if (!config.PartyHighlights || heal.Rows == 0 || !list->AtkUnitBase.IsVisible) return heal;
        for (int i = 0; i < members.Length; i++)
        {
            if ((heal.Rows & (1 << i)) == 0) continue;
            if (i < 8 ? i >= list->MemberCount : i - 8 >= list->TrustCount) continue;
            ref var row = ref (i < 8 ? ref list->PartyMembers[i] : ref list->TrustMembers[i - 8]);
            var gauge = row.HPGaugeComponent;
            if (gauge == null || gauge->OwnerNode == null) continue;
            var node = &gauge->OwnerNode->AtkResNode;
            if (!HotbarPrototype.Visible(node)) continue;
            var name = row.Name;
            if (name == null || !HotbarPrototype.Visible(&name->AtkResNode)) continue;
            ref var text = ref name->AtkResNode;
            ushort width, height;
            name->GetTextDrawSize(&width, &height);
            // Measure actual screen spacing across both player and companion rows.
            float pitch = float.PositiveInfinity;
            for (int j = 0; j < members.Length; j++)
            {
                if (j == i || (j < 8 ? j >= list->MemberCount : j - 8 >= list->TrustCount)) continue;
                var other = j < 8 ? list->PartyMembers[j].HPGaugeComponent : list->TrustMembers[j - 8].HPGaugeComponent;
                if (other == null || other->OwnerNode == null) continue;
                var neighbor = &other->OwnerNode->AtkResNode;
                if (!HotbarPrototype.Visible(neighbor)) continue;
                float gap = MathF.Abs(neighbor->ScreenY - node->ScreenY);
                if (gap > 0) pitch = MathF.Min(pitch, gap);
            }
            if (!float.IsFinite(pitch)) pitch = list->RowHeight * node->Transform.M22;
            var bounds = HighlightBounds.PartyRow(new(node->ScreenX, node->ScreenY),
                node->Width * node->Transform.M11, text.ScreenX,
                text.ScreenX + width * text.Transform.M11, pitch);
            HotbarPrototype.DrawHighlight(ImGui.GetForegroundDrawList(), bounds.Min, bounds.Max - bounds.Min,
                heal.Color, config, ImGui.GetTime(), partyRow: true);
        }
        return heal;

        bool Ready(uint action, uint target) =>
            am->GetActionStatus(ActionType.Action, am->GetAdjustedActionId(action), target,
                action is 140 or 3570, false) == 0;
    }
}
