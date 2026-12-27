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
        var brightness = config.Pulse ? HighlightBounds.Brightness(ImGui.GetTime()) : 1f;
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
                // The slot container includes padding. Use the actual icon's screen
                // transform, which already incorporates the hotbar and HUD scales.
                ref var node = ref icon->AtkResNode;
                var origin = new Vector2(node.ScreenX, node.ScreenY);
                var size = new Vector2(node.Width * node.Transform.M11, node.Height * node.Transform.M22);
                var draw = ImGui.GetForegroundDrawList();
                var c = button == guide.Primary ? config.Primary : button == guide.Secondary ? config.Secondary : config.Melee;
                for (int layer = 0; layer < HighlightBounds.Layers; layer++)
                {
                    if (!HighlightBounds.TryFit(origin, size, layer, out var outline)) break;
                    // Bright core with a softer falloff toward the icon center.
                    var glow = layer == 1 ? Vector4.Lerp(c, Vector4.One, 0.45f) : c;
                    glow.W = c.W * brightness * (layer switch { 0 => 0.85f, 1 => 1f, 2 => 0.65f, _ => 0.32f });
                    var color = ImGui.ColorConvertFloat4ToU32(glow);
                    draw.AddRect(outline.Min, outline.Max, color, 5f, ImDrawFlags.None, outline.Thickness);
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
