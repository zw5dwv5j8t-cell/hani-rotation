using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaniRotation;

// Read-only proof of concept: locate recommended buttons and draw an overlay.
internal sealed class HotbarPrototype(IGameGui gui, Configuration config, CombatState state)
{
    private static readonly string[] Names = ["_ActionBar", "_ActionBar01", "_ActionBar02", "_ActionBar03", "_ActionBar04", "_ActionBar05", "_ActionBar06", "_ActionBar07", "_ActionBar08", "_ActionBar09"];


    public unsafe void Draw()
    {
        if (!config.Enabled) return;
        var guide = state.Read(config.Aoe);
        if (guide.Primary == 0) return;
        var framework = Framework.Instance();
        var ui = framework == null ? null : framework->GetUIModule();
        var bars = ui == null ? null : ui->GetRaptureHotbarModule();
        if (bars == null) return;
        foreach (var name in Names)
        {
            var bar = (AddonActionBarBase*)gui.GetAddonByName(name, 1).Address;
            if (bar == null || !bar->AtkUnitBase.IsVisible || !Visible(bar->AtkUnitBase.RootNode)) continue;
            var id = bar->RaptureHotbarId;
            if (id >= bars->Hotbars.Length) continue;
            var slots = bar->ActionBarSlotVector.AsSpan();
            ref var hotbar = ref bars->Hotbars[id];
            for (var i = 0; i < slots.Length && i < hotbar.Slots.Length; i++)
            {
                ref var action = ref hotbar.Slots[i];
                if (action.CommandType != RaptureHotbarModule.HotbarSlotType.Action) continue;
                var button = Rotation.Button(action.CommandId);
                if (button == 0 || (button != guide.Primary && button != guide.Secondary && button != guide.Approach)) continue;
                var icon = slots[i].Icon;
                if (icon == null || !Visible(&icon->AtkResNode)) continue;
                var node = icon->AtkResNode.ParentNode;
                node = node == null ? null : node->ParentNode;
                if (node == null) continue;
                var p = new Vector2(node->ScreenX, node->ScreenY);
                var size = new Vector2(node->Width, node->Height) * bar->AtkUnitBase.Scale;
                if (size.X <= 0 || size.Y <= 0) continue;
                var draw = ImGui.GetForegroundDrawList();
                var c = button == guide.Primary ? config.Primary : button == guide.Secondary ? config.Secondary : config.Melee;
                for (var n = 4; n >= 1; n--) {
                    var alpha = c.W * (0.12f + (4 - n) * 0.18f);
                    var color = ImGui.ColorConvertFloat4ToU32(new Vector4(c.X, c.Y, c.Z, alpha));
                    draw.AddRect(p - new Vector2(n), p + size + new Vector2(n), color, 5f, ImDrawFlags.None, 2f);
                }
            }
        }
    }
    private static unsafe bool Visible(AtkResNode* node)
    {
        if (node == null) return false;
        while (node != null) { if (!node->IsVisible()) return false; node = node->ParentNode; }
        return true;
    }
}
