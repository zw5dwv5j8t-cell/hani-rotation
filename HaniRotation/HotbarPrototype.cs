using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaniRotation;

// Read-only proof of concept: locate recommended buttons and draw an overlay.
internal sealed class HotbarPrototype(IGameGui gui, Configuration config, CombatState state, GapReports reports, HealingOverlay healing, MitigationOverlay mitigation)
{
    private static readonly string[] Names = ["_ActionBar", "_ActionBar01", "_ActionBar02", "_ActionBar03", "_ActionBar04", "_ActionBar05", "_ActionBar06", "_ActionBar07", "_ActionBar08", "_ActionBar09"];


    private Guidance reportPick;
    private GapReport Capture(int reason, uint previous) => state.Capture(reason, previous, config.Aoe, reportPick);

    private void Observe(Guidance guide, uint visible, bool suppressed)
    {
        if (!config.AutoReport) return;
        long now = System.Environment.TickCount64;
        bool combat = state.InCombat;
        reportPick = guide == default ? state.Attempt : guide;
        bool eligible = combat && !suppressed && state.ReportTarget != 0;
        int reason = GapReports.Reason(eligible, visible, reportPick != default, guide != default);
        reports.Observe(now, eligible ? state.Job : JobId.None, config.Aoe, reason, visible, reason == 0 ? null : Capture, eligible ? state.ReportTarget : 0);
        reports.Pump(now, combat);
    }

    public unsafe void Draw()
    {
        if (!config.Enabled) { Observe(default, 0, true); return; }
        var guide = state.Read(config.Aoe);
        bool hadDamage = guide != default;
        if (guide.Secondary == 16144) state.ZoneSlots = 0;
        var job = config.HealingEnabled ? state.Job : JobId.None;
        var heal = Healing.Probe(job) != 0 ? healing.ReadAndDraw(job) : default;
        // Keep the damage spell from consuming Eukrasia during a shield prompt.
        if (job == JobId.Sage && heal.Preventive && heal.Action is 24290 or 24284 or 24286) guide = default;
        var warning = mitigation.Read(state.Job);
        if (warning.Action is 24290 or 24286) guide = default;
        if (config.DamageDiagnostics)
        {
            state.Diagnostic = guide != default ? "Waiting for hotbar" :
                hadDamage ? "Shield takes priority" :
                state.Attempt == default ? state.Pause : $"Blocked · {state.Attempt.Primary} / {state.Attempt.Secondary}";
            if (!hadDamage && state.ReportTarget != 0 && heal.Action == 0 && warning.Action == 0) state.LastGap = state.Diagnostic;
        }
        else state.LastGap = "";
        bool suppressed = (hadDamage && guide == default) || heal.Action != 0 || warning.Action != 0;
        if (guide == default) Observe(default, 0, suppressed);
        if (guide == default && heal.Action == 0 && warning.Action == 0) return;
        var framework = Framework.Instance();
        var ui = framework == null ? null : framework->GetUIModule();
        var bars = ui == null ? null : ui->GetRaptureHotbarModule();
        if (bars == null) { Observe(default, 0, true); return; }
        var time = ImGui.GetTime();
        int matches = 0;
        uint visible = 0;
        foreach (var name in Names)
        {
            var bar = (AddonActionBarBase*)gui.GetAddonByName(name, 1).Address;
            if (bar == null || bar->DisplayPetBar || !bar->AtkUnitBase.IsVisible || !Visible(bar->AtkUnitBase.RootNode)) continue;
            var id = bar->RaptureHotbarId;
            if (id >= bars->Hotbars.Length) continue;
            var slots = bar->ActionBarSlotVector.AsSpan();
            ref var hotbar = ref bars->Hotbars[id];
            for (var i = 0; i < slots.Length && i < hotbar.Slots.Length; i++)
            {
                ref var action = ref hotbar.Slots[i];
                if (action.CommandType != RaptureHotbarModule.HotbarSlotType.Action) continue;
                var button = Jobs.Button(action.CommandId);
                // Optional action replacement can put the follow-up on the original key.
                if (button is 7383 or 7520 or 7521 || Jobs.IsFollowUp(button, guide) || (guide.Primary == 37009 && button == 136) || (guide.Secondary == 37012 && button == 7436) ||
                    (guide.Secondary == 37029 && button == 16552) ||
                    (guide.Primary == 3538 && button == 20) || (guide.Primary == 16153 && button == 16138) ||
                    (guide.Primary == 36932 && button == 16472) || (guide.Primary == 36937 && button == 16164) ||
                    (guide.Primary == 36952 && button is 3554 or 3556) ||
                    (guide.Primary is >= 34627 and <= 34630 && button is 34606 or 34607 or 34614 or 34615 or 34621 or 34622 or 34624 or 34625) ||
                    (guide.Secondary == 7399 && button == 92) || (guide.Secondary == 7400 && button == 3555) ||
                    (guide.Primary == 25774 && button == 16493) || (guide.Secondary == 36969 && button == 24394) ||
                    (guide.Primary is >= 15999 and <= 16002 && button is >= 15989 and <= 15996) ||
                    (button == 107 && guide.Primary == 36976) || (button == 25785 && guide.Primary == 36977) ||
                    (button == 3559 && guide.Secondary == 7404) || (button == 7414 && guide.Primary == 36982) ||
                    (button == 16011 && guide.Primary == 25792) || (button == 15997 && guide.Primary == 36983) ||
                    (button == 34662 && guide.Primary == 34663) || (button == 25801 && guide.Secondary == 36991) ||
                    (button == 142 && guide.Primary == 141))
                {
                    var actions = FFXIVClientStructs.FFXIV.Client.Game.ActionManager.Instance();
                    if (actions == null) continue;
                    button = Jobs.DisplayButton(actions->GetAdjustedActionId(action.CommandId));
                }
                if ((button == 16536 && warning.Action == 37011) || (button == 16559 && warning.Action == 37031))
                {
                    var am = FFXIVClientStructs.FFXIV.Client.Game.ActionManager.Instance();
                    if (am != null) button = Jobs.DisplayButton(am->GetAdjustedActionId(action.CommandId));
                }
                if (button == 0 || (button != guide.Primary && button != guide.Secondary && button != guide.Approach && button != heal.Action && button != warning.Action)) continue;
                var icon = slots[i].Icon;
                if (icon == null || !Visible(&icon->AtkResNode)) continue;
                // The slot container includes padding. Use the actual icon's screen
                // transform, which already incorporates the hotbar and HUD scales.
                ref var node = ref icon->AtkResNode;
                if (button == 16144 && guide.Secondary == button) state.ZoneSlots++;
                if (button == guide.Primary || button == guide.Secondary || button == guide.Approach) { matches++; if (visible == 0 || button == guide.Primary) visible = button; }
                var origin = new Vector2(node.ScreenX, node.ScreenY);
                var size = new Vector2(node.Width * node.Transform.M11, node.Height * node.Transform.M22);
                var c = button == warning.Action ? config.MitigationColor : button == heal.Action ? heal.Color(config) : button == guide.Primary ? config.Primary : button == guide.Secondary ? config.Secondary : config.Melee;
                DrawHighlight(ImGui.GetForegroundDrawList(), origin, size, c, config, time, urgent: button == warning.Action && warning.Urgent);
            }
        }
        if (guide != default) Observe(guide, visible, suppressed);
        if (config.DamageDiagnostics && guide != default)
        {
            state.Diagnostic = $"Main {guide.Primary} · Weave {guide.Secondary} · Range {guide.Approach} · Visible {matches}";
            if (matches == 0) state.LastGap = state.Diagnostic;
        }
    }

    internal static void DrawHighlight(ImDrawListPtr draw, Vector2 origin, Vector2 size, Vector4 c, Configuration config, double time, bool partyRow = false, bool urgent = false)
    {
        float intensity = urgent ? 1f : config.GlowPercent / 100f;
        if (urgent)
        {
            // Fixed halo also works with motion disabled or shared glow at zero.
            for (int i = 1; i <= 5; i++)
            {
                var pad = new Vector2(i);
                var halo = c;
                halo.W *= .65f - .11f * i;
                draw.AddRect(origin - pad, origin + size + pad, ImGui.ColorConvertFloat4ToU32(halo), 6 + i, ImDrawFlags.None, 2);
            }
        }
        bool animate = config.Pulse && intensity > 0;
        float brightness = animate ? HighlightBounds.Brightness(time) : 1f;
        for (int layer = 0; layer < HighlightBounds.Layers; layer++)
        {
            if (layer > 0 && intensity == 0) break;
            if (!HighlightBounds.TryFit(origin, size, layer, out var outline, partyRow ? 100 : config.SizePercent, config.BorderPixels)) break;
            var glow = layer == 1 ? Vector4.Lerp(c, Vector4.One, intensity * .7f) : c;
            glow.W = c.W * brightness * (layer switch { 0 => 1f, 1 => intensity, 2 => intensity * .8f, _ => intensity * .45f });
            draw.AddRect(outline.Min, outline.Max, ImGui.ColorConvertFloat4ToU32(glow), 5f, ImDrawFlags.None, outline.Thickness);
            if (layer != 1 || !animate) continue;

            // Two opposite glints with fading tails follow the rounded border.
            for (int i = 0; i < 2; i++)
            {
                float phase = (float)(time / 1.6 % 1) + i * .5f;
                var previous = outline.Edge(phase - .15f);
                for (int j = 1; j <= 12; j++)
                {
                    float progress = j / 12f;
                    var next = outline.Edge(phase - .15f * (1 - progress));
                    var shine = Vector4.Lerp(c, Vector4.One, progress);
                    shine.W = c.W * intensity * progress;
                    draw.AddLine(previous, next, ImGui.ColorConvertFloat4ToU32(shine), outline.Thickness + 1);
                    previous = next;
                }
                draw.AddCircleFilled(previous, outline.Thickness / 2 + 1.4f,
                    ImGui.ColorConvertFloat4ToU32(new Vector4(1, 1, 1, c.W * intensity)));
            }
        }
    }

    internal static unsafe bool Visible(AtkResNode* node)
    {
        if (node == null) return false;
        while (node != null) { if (!node->IsVisible()) return false; node = node->ParentNode; }
        return true;
    }
}
