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


    private GapReport Capture(Failure failure, uint previous) => state.Capture(failure, previous, config.Aoe);

    private void Observe(Frame frame, Cue drawn, Heal heal, uint mitigation, bool enabled, bool pvp = false)
    {
        if (!config.AutoReport && !config.DamageDiagnostics) { state.LastGap = ""; return; }
        long now = System.Environment.TickCount64;
        bool combat = state.InCombat;
        bool eligible = enabled && combat && state.ReportTarget != 0;
        var failure = eligible ? frame.Missing(drawn) : default;
        reports.Observe(now, eligible ? state.Job : JobId.None, !pvp && config.Aoe, failure, frame.Visible(drawn),
            config.AutoReport && failure.Reason != 0 ? Capture : null, eligible ? state.ReportTarget : 0, drawn == Cue.None && (!frame.SilenceBlocked || failure.Reason != 0), pvp);
        if (config.AutoReport) reports.Pump(now, combat);
        if (!config.DamageDiagnostics || !enabled) { state.LastGap = ""; return; }

        static string Picks(Guidance g) => $"{g.Primary}/{g.Secondary}/{g.Approach}";
        string support = $"Heal {heal.Action} · party {heal.Rows != 0 && config.PartyHighlights} · mitigation {mitigation}";
        state.Diagnostic = $"{state.Resources}\n{(frame.Reserved ? "Shield priority" : frame.Attempt == default ? state.Pause : "Main/weave/range")} " +
            $"{Picks(state.Original)} → {Picks(frame.Attempt)} → {Picks(frame.Guide)}" +
            (state.FirstCheck != frame.Main ? $"\nFirst {state.FirstCheck}" : "") +
            $"\nMain {frame.Main}\nWeave {frame.Weave}\nRange {frame.Range}\n{support}\nDrawn {drawn} · silent {reports.SilentMs}ms";
        bool missingHeal = heal.Action != 0 && (drawn & Cue.Heal) == 0;
        bool missingMitigation = mitigation != 0 && (drawn & Cue.Mitigation) == 0;
        if (missingHeal || missingMitigation)
            state.LastSupport = $"Missing {(missingHeal ? "heal " + heal.Action : "")} {(missingMitigation ? "mitigation " + mitigation : "")} · drawn {drawn}";
        // Keep pre-pull diagnostics local. Automatic reports remain combat-only.
        if (!pvp && !combat && state.ReportTarget != 0 && state.Job == JobId.RedMage)
        {
            var opener = frame.Missing(drawn);
            if (opener.Reason != 0) state.LastGap = $"Before combat · {opener}\n{state.Diagnostic}";
        }
        if (failure.Reason != 0) state.LastGap = $"{failure}\n{state.Diagnostic}";
    }

    public bool EsunaDrawn { get; private set; }
    public EsunaNotice? EsunaTarget { get; private set; }

    public unsafe void Draw()
    {
        EsunaTarget = null;
        EsunaDrawn = false;
        if (!config.Enabled) { Observe(default, Cue.None, default, 0, false); return; }
        bool pvp = state.InPvp;
        bool trace = config.AutoReport || config.DamageDiagnostics;
        var kit = pvp && config.OtherJobsPvpEnabled ? PvpKit.For(state.Job) : null;
        var guide = pvp ? state.ReadPvp(config.RedMagePvpEnabled, trace, kit)
            : state.Read(config.Aoe, trace, config.DamageDiagnostics);
        if (!pvp && state.Incapacitated)
        {
            reports.PausePve(System.Environment.TickCount64);
            state.Diagnostic = config.DamageDiagnostics ? state.Pause : "";
            return; // Also suppress healing, party and mitigation highlights.
        }
        if (guide.Secondary == 16144) state.ZoneSlots = 0;
        var job = !pvp && config.HealingEnabled ? state.Job : JobId.None;
        EsunaNotice? target = null;
        var heal = Healing.Probe(job) != 0 ? healing.Read(job, out target) : default;
        EsunaTarget = target;
        uint esuna = target == null ? 0 : Healing.Esuna;
        var am = FFXIVClientStructs.FFXIV.Client.Game.ActionManager.Instance();
        uint adjustedHeal = job == JobId.Sage && am != null && heal.Action is 24284 or 24286
            ? am->GetAdjustedActionId(heal.Action) : 0;
        bool shield = heal.ReservesEukrasia(adjustedHeal);
        var warning = pvp ? default : mitigation.Read(state.Job, shield && heal.Emergency);
        (heal, guide) = heal.ResolveShield(shield, warning.Action, guide);
        var frame = new Frame(state.Attempt, guide, state.Main, state.Weave, state.Range,
            shield || warning.Action is 24290 or 24286);
        Cue drawn = healing.Draw(heal) ? Cue.Party : Cue.None;
        if (warning.Incoming) drawn |= Cue.Incoming;
        bool fallback = !pvp && Rotation.JoltFallback(state.Attempt.Primary, state.OpeningJolt, drawn);
        if (!fallback && esuna == 0 && guide == default && heal.Action == 0 && warning.Action == 0)
        {
            Observe(frame, drawn, heal, warning.Requested, true, pvp);
            return;
        }
        var framework = Framework.Instance();
        var ui = framework == null ? null : framework->GetUIModule();
        var bars = ui == null ? null : ui->GetRaptureHotbarModule();
        if (bars == null) { Observe(frame, drawn, heal, warning.Requested, true, pvp); return; }
        if (bars->PvPHotbarsActive != pvp) { Observe(default, Cue.None, default, 0, false, pvp); return; }
        uint rdmRequest = guide.Primary != 0 ? guide.Primary : guide.Approach;
        uint rdmExpected = !pvp && am != null && state.Job == JobId.RedMage && Jobs.RedMagePair(rdmRequest, rdmRequest)
            ? am->GetAdjustedActionId(rdmRequest) : 0;
        Vector2 joltOrigin = default, joltSize = default;
        var time = ImGui.GetTime();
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
                bool combo = pvp && action.ApparentActionMode == HotbarSlotApparentActionMode.PvPCombo;
                if (!combo && action.CommandType != RaptureHotbarModule.HotbarSlotType.Action) continue;
                uint button;
                if (kit != null)
                {
                    if (am == null) continue;
                    uint command = action.CommandId;
                    uint adjusted = !combo && (kit.Family(command) != null || (command != 0 && command == kit.Barrier) ||
                        command is RedMagePvp.Guard or RedMagePvp.Purify or RedMagePvp.Recuperate)
                        ? am->GetAdjustedActionId(command) : 0;
                    button = kit.Display(command,adjusted,action.ApparentActionId,combo);
                }
                else if (pvp)
                {
                    if (am == null) continue;
                    uint adjusted = !combo && RedMagePvp.Base(action.CommandId) != 0
                        ? am->GetAdjustedActionId(action.CommandId) : 0;
                    if (action.CommandId == RedMagePvp.Riposte)
                        adjusted = RedMagePvp.SwordStep(adjusted,am->Combo.Timer > 0 ? am->Combo.Action : 0);
                    button = RedMagePvp.Display(action.CommandId,adjusted,action.ApparentActionId,combo);
                    if (state.Main.Preview) button = RedMagePvp.PreviewButton(button,guide.Primary);
                }
                else
                {
                    button = Jobs.Button(action.CommandId);
                    if (Jobs.NeedsAdjustment(button, guide))
                    {
                        if (am == null) continue;
                        button = Jobs.DisplayButton(am->GetAdjustedActionId(action.CommandId));
                    }
                    else if (rdmExpected != 0 && Jobs.RedMagePair(rdmRequest, button))
                        button = Jobs.RedMageDisplay(rdmRequest, rdmExpected, button, am->GetAdjustedActionId(action.CommandId));
                    if ((button == 16536 && warning.Action == 37011) || (button == 16559 && warning.Action == 37031))
                    {
                        if (am != null) button = Jobs.DisplayButton(am->GetAdjustedActionId(action.CommandId));
                    }
                }
                bool jolt = fallback && button == 7503;
                if (button == 0 || (!jolt && button != guide.Primary && button != guide.Secondary && button != guide.Approach && button != esuna && button != heal.Action && button != warning.Action)) continue;
                var icon = slots[i].Icon;
                if (icon == null || !Visible(&icon->AtkResNode)) continue;
                // The slot container includes padding. Use the actual icon's screen
                // transform, which already incorporates the hotbar and HUD scales.
                ref var node = ref icon->AtkResNode;
                var origin = new Vector2(node.ScreenX, node.ScreenY);
                var size = new Vector2(node.Width * node.Transform.M11, node.Height * node.Transform.M22);
                if (jolt)
                {
                    joltOrigin = origin;
                    joltSize = size;
                    continue;
                }
                var c = button == esuna ? Configuration.EsunaColor : button == warning.Action ? config.MitigationColor : button == heal.Action ? heal.Color(config) : button == guide.Primary ? config.Primary : button == guide.Secondary ? config.Secondary : config.Melee;
                if (!DrawHighlight(ImGui.GetForegroundDrawList(), origin, size, c, config, time, urgent: button == warning.Action && warning.Urgent)) continue;
                if (button == esuna) EsunaDrawn = true;
                drawn |= frame.Slot(button, heal.Action, warning.Action);
                if (button == 16144 && guide.Secondary == button) state.ZoneSlots++;
            }
        }
        // Wait until every bar has been checked so a later preferred slot wins.
        if (fallback && joltSize != default && Rotation.JoltFallback(state.Attempt.Primary, state.OpeningJolt, drawn))
        {
            bool close = state.OpeningJolt.Result == Availability.Ready;
            if (DrawHighlight(ImGui.GetForegroundDrawList(), joltOrigin, joltSize,
                close ? config.Primary : config.Melee, config, time))
            {
                drawn |= close ? Cue.Primary : Cue.Approach;
                frame = frame with { Attempt = new(7503, 0, 0), Main = state.OpeningJolt,
                    Guide = close ? new(7503, 0, 0) : new(0, 0, 7503) };
            }
        }
        Observe(frame, drawn, heal, warning.Requested, true, pvp);
    }

    internal static bool DrawHighlight(ImDrawListPtr draw, Vector2 origin, Vector2 size, Vector4 c, Configuration config, double time, bool partyRow = false, bool urgent = false)
    {
        bool drawn = false;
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
            drawn = c.W > 0;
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
        return drawn;
    }

    internal static unsafe bool Visible(AtkResNode* node)
    {
        if (node == null) return false;
        while (node != null) { if (!node->IsVisible()) return false; node = node->ParentNode; }
        return true;
    }
}
