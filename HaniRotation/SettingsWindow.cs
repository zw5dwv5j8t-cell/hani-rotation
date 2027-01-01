using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HaniRotation;

internal sealed class SettingsWindow : Window
{
    private readonly Configuration config;
    private readonly GapReports reports;
    private readonly Func<string> job;
    private readonly PendingSettings edits;
    private readonly Func<bool> openUpdates;
    private static readonly Version Installed = typeof(Plugin).Assembly.GetName().Version!;
    private readonly UpdateCheck updates;
    private bool updateFailed;
    public SettingsWindow(Configuration config, GapReports reports, Func<string> job, Action save, Func<System.Threading.Tasks.Task<Version?>> query, Func<bool> openUpdates) : base("Hani Rotation###HaniRotationSettings")
    {
        this.job = job; this.reports = reports;
        updates = new UpdateCheck(Installed, query);
        this.config = config; edits = new PendingSettings(save); this.openUpdates = openUpdates;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(340, 140), MaximumSize = new Vector2(650, 700) };
        Flags = ImGuiWindowFlags.AlwaysAutoResize;
    }
    public void Flush() => edits.Flush();
    public override void OnOpen()
    {
        updateFailed = false;
        updates.Refresh(Environment.TickCount64, opened: true);
    }
    private bool previewEsuna;
    public override void OnClose() { previewEsuna = false; Flush(); }

    public (bool Banner, int Click, bool Preview) DrawEsuna(EsunaNotice? target, Func<uint, bool> selectTarget)
    {
        bool preview = IsOpen && !config.EsunaLocked && previewEsuna && config.HealingEnabled && config.EsunaEnabled;
        if (!preview && target == null) return default;
        int click = 0;
        var notice = target ?? new EsunaNotice(0, "Player Name", 2);
        string label = notice.Label;
        var viewport = ImGui.GetMainViewport();
        var padding = new Vector2(14, 8);
        var size = ImGui.CalcTextSize(label) + 2 * padding;
        var travel = Vector2.Max(Vector2.One, viewport.Size - size);
        var pos = viewport.Pos + config.EsunaPosition * travel;
        ImGui.SetNextWindowPos(pos);
        ImGui.SetNextWindowSize(size);
        if (ImGui.Begin("###HaniEsunaPosition", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoFocusOnAppearing))
        {
            ImGui.SetCursorScreenPos(pos);
            // Changing priority between press and release cancels the old button's click.
            if (ImGui.InvisibleButton(preview ? "Drag Esuna" : $"Esuna-{notice.Id}", size) && !preview)
                click = selectTarget(notice.Id) ? 1 : 2;
            if (preview && ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            {
                config.EsunaPosition = Vector2.Clamp(config.EsunaPosition + ImGui.GetIO().MouseDelta / travel,
                    Vector2.Zero, Vector2.One);
                edits.Changed();
            }
            if (preview && ImGui.IsItemDeactivated()) Flush();
        }
        ImGui.End();
        var draw = ImGui.GetForegroundDrawList();
        draw.AddRectFilled(pos, pos + size, 0xF0241C14, 7);
        uint color = ImGui.ColorConvertFloat4ToU32(Configuration.EsunaColor);
        draw.AddRect(pos, pos + size, color, 7);
        draw.AddText(pos + padding, color, label);
        return (true, click, preview);
    }

    public override void Draw()
    {
        DrawControls();
        if (!ImGui.IsAnyItemActive()) Flush();
    }

    private void DrawControls()
    {
        var enabled = config.Enabled;
        if (ImGui.Checkbox("Show highlights", ref enabled)) { config.Enabled = enabled; edits.Changed(); }
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextWrapped($"Auto-detect · {job()}");
        bool pvp = config.RedMagePvpEnabled;
        if (ImGui.Checkbox("Red Mage PvP", ref pvp)) { config.RedMagePvpEnabled = pvp; edits.Changed(); }
        bool others = config.OtherJobsPvpEnabled;
        if (ImGui.Checkbox("PvP for the other 20 jobs", ref others)) { config.OtherJobsPvpEnabled = others; edits.Changed(); }
        if (others) ImGui.TextWrapped("Core attacks and shared defenses. Choose party heals, movement and limit breaks yourself.");
        if (pvp || others) ImGui.TextWrapped("PvP switches automatically. Green shows the priority action, blue an optional ability. Choose movement yourself. Optional automatic reports label PvP gaps separately.");
        if (ImGui.CollapsingHeader("Damage")) DrawDamage();
        if (ImGui.CollapsingHeader("Healing")) DrawHealing();
        if (ImGui.CollapsingHeader("Mitigation")) DrawMitigation();
        if (ImGui.CollapsingHeader("Diagnostics"))
        {
            ImGui.TextWrapped("After combat, send missing PvE and PvP highlights (even with other highlights) after 1.5 seconds of the same failure to Hani Rotation’s private Cloudflare database for 30 days.");
            ImGui.TextWrapped("Includes job, level, mode, requested and adjusted actions, casting state and cast ID, range/visibility result, status IDs, resources, distance and timings. No names or chat. Cloudflare sees your IP for rate limiting.");
            bool report = config.AutoReport;
            if (ImGui.Checkbox("Automatically report missing recommendations", ref report))
            {
                config.AutoReport = report;
                reports.Clear();
                edits.Changed();
                Flush();
            }
            if (report)
            {
                bool esuna = config.ReportEsuna;
                if (ImGui.Checkbox("Include Esuna diagnostics", ref esuna))
                {
                    config.ReportEsuna = esuna;
                    if (!esuna) reports.ClearEsuna();
                    edits.Changed();
                    Flush();
                }
                ImGui.TextWrapped("Includes successful and missing Esuna prompts in combat, eligible counts, lock state, drawing and click results. No names, player IDs or screen positions. Turning this off clears pending Esuna reports.");
                if (esuna && reports.LastEsuna is { } e)
                    ImGui.TextWrapped($"Last Esuna · {e.eligible} eligible → {e.next} · banner {e.banner} · hotbar {e.hotbar} · click {e.click}");
                ImGui.TextUnformatted($"This session · Pending {reports.Pending} · Sent {reports.Sent}");
                if (reports.Last is { } gap)
                    ImGui.TextUnformatted($"Last gap · {(gap.pvp ? "PvP" : "PvE")} · {Jobs.Name((JobId)gap.job)} · {(gap.reason == 3 ? "No recommendation" : gap.action.ToString())} · {gap.ms} ms");
                ImGui.TextDisabled("Turning off clears pending reports.");
            }
        }
        if (ImGui.CollapsingHeader("Shared appearance")) DrawAppearance();
        ImGui.Separator();
        updates.Refresh(Environment.TickCount64);
        ImGui.TextDisabled($"v{Installed}");
        ImGui.SameLine();
        ImGui.TextUnformatted(updates.Status);
        if (updates.Available)
        {
            if (ImGui.Button("Update now")) updateFailed = !openUpdates();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Open Hani Rotation in Dalamud to confirm the update.");
            if (updateFailed) ImGui.TextUnformatted("Open /xlplugins to update.");
        }
        ImGui.Spacing();
    }

    private void DrawAppearance()
    {
        ImGui.BeginGroup();
        var size = config.SizePercent;
        var border = config.BorderPixels;
        var glow = config.GlowPercent;
        ImGui.SetNextItemWidth(155);
        if (ImGui.SliderInt("Size", ref size, 70, 120, "%d%%")) { config.SizePercent = size; edits.Changed(); }
        ImGui.SetNextItemWidth(155);
        if (ImGui.SliderInt("Border thickness", ref border, 1, 5, "%d px")) { config.BorderPixels = border; edits.Changed(); }
        ImGui.SetNextItemWidth(155);
        if (ImGui.SliderInt("Glow", ref glow, 0, 100, "%d%%")) { config.GlowPercent = glow; edits.Changed(); }
        ImGui.EndGroup();
        ImGui.SameLine();
        var pos = ImGui.GetCursorScreenPos() + new Vector2(8);
        ImGui.Dummy(new Vector2(60));
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(pos, pos + new Vector2(44), 0xff322622, 5f);
        HotbarPrototype.DrawHighlight(draw, pos, new Vector2(44), config.Primary, config, ImGui.GetTime());
        var pulse = config.Pulse;
        if (ImGui.Checkbox("Pulse and glimmer", ref pulse)) { config.Pulse = pulse; edits.Changed(); }
        ImGui.SameLine();
        if (ImGui.Button("Reset sliders")) { config.ResetSliders(); edits.Changed(); }
    }

    private void DrawDamage()
    {
        var diagnostics = config.DamageDiagnostics;
        if (ImGui.Checkbox("Show damage diagnostics", ref diagnostics)) { config.DamageDiagnostics = diagnostics; edits.Changed(); }
        if (ImGui.RadioButton("Single Target", !config.Aoe) && config.Aoe) { config.Aoe = false; edits.Changed(); }
        ImGui.SameLine();
        if (ImGui.RadioButton("AoE (groups)", config.Aoe) && !config.Aoe) { config.Aoe = true; edits.Changed(); }
        ImGui.TextDisabled(config.Aoe ? "Use against groups of enemies." : "Use against one enemy or a boss.");
        var primary = config.Primary;
        var secondary = config.Secondary;
        var melee = config.Melee;
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Next action", ref primary, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Primary = primary; edits.Changed(); }
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Use between actions", ref secondary, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Secondary = secondary; edits.Changed(); }
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Move closer", ref melee, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Melee = melee; edits.Changed(); }
        ImGui.Spacing();
        if (ImGui.Button("Reset colors")) { config.Primary = Configuration.DefaultPrimary; config.Secondary = Configuration.DefaultSecondary; config.Melee = Configuration.DefaultMelee; edits.Changed(); }
    }

    private void DrawMitigation()
    {
        config.MitigationEnabled = Toggle("Warn about known raidwide casts", config.MitigationEnabled);
        if (!config.MitigationEnabled) return;
        int seconds = config.WarningSeconds;
        ImGui.SetNextItemWidth(155);
        if (ImGui.SliderInt("Warning time", ref seconds, 1, 10, "%d s"))
        { config.WarningSeconds = seconds; edits.Changed(); }
        config.SkipCovered = Toggle("Skip active mitigation of the same kind", config.SkipCovered);
        config.PreShield = Toggle("Suggest preemptive shields", config.PreShield);
        config.ShowIncoming = Toggle("Show attack name and countdown", config.ShowIncoming);
        config.ExtraGlow = Toggle("Extra glow for the entire warning", config.ExtraGlow);
        var color = config.MitigationColor;
        if (ImGui.ColorEdit4("Mitigation highlight", ref color, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha))
        { config.MitigationColor = color; edits.Changed(); }
        if (ImGui.Button("Reset mitigation color"))
        { config.MitigationColor = Configuration.DefaultMitigation; edits.Changed(); }
        ImGui.SameLine();
        var pos = ImGui.GetCursorScreenPos() + new Vector2(8);
        ImGui.Dummy(new Vector2(60));
        HotbarPrototype.DrawHighlight(ImGui.GetWindowDrawList(), pos, new Vector2(44),
            config.MitigationColor, config, ImGui.GetTime(), urgent: config.ExtraGlow);
        bool Toggle(string label, bool value)
        {
            if (ImGui.Checkbox(label, ref value)) edits.Changed();
            return value;
        }
    }

    private void SetEsunaLock(bool locked)
    {
        config.EsunaLocked = locked;
        previewEsuna = !locked;
        edits.Changed();
        Flush();
    }

    private void DrawHealing()
    {
        ImGui.TextDisabled("White Mage, Scholar, Astrologian and Sage");
        var enabled = config.HealingEnabled;
        if (ImGui.Checkbox("Suggest heals", ref enabled)) { config.HealingEnabled = enabled; edits.Changed(); }
        if (!enabled) return;
        bool esuna = config.EsunaEnabled;
        if (ImGui.Checkbox("Esuna notification and hotbar highlight", ref esuna))
        {
            config.EsunaEnabled = esuna;
            previewEsuna = false;
            edits.Changed();
        }
        if (esuna)
        {
            ImGui.TextWrapped("Click the live notification to target the named player. Cast Esuna yourself.");
            if (ImGui.Button(previewEsuna ? "Lock here" : "Test location"))
                SetEsunaLock(previewEsuna);
            ImGui.SameLine();
            bool locked = config.EsunaLocked;
            if (ImGui.Checkbox("Lock Esuna notification position", ref locked))
                SetEsunaLock(locked);
            if (previewEsuna)
            {
                ImGui.TextWrapped("Drag the notification, then click Lock here. Preview clicks never change your target.");
                if (ImGui.Button("Reset Esuna position")) { config.EsunaPosition = new(.5f, .35f); edits.Changed(); }
            }
        }
        config.HealingColor = Color("Direct heal", config.HealingColor);
        config.EmergencyColor = Color("Emergency", config.EmergencyColor);
        config.PreventiveColor = Color("Regeneration and shields", config.PreventiveColor);
        if (ImGui.Button("Reset healing colors"))
        {
            config.HealingColor = Configuration.DefaultHealing;
            config.EmergencyColor = Configuration.DefaultEmergency;
            config.PreventiveColor = Configuration.DefaultPreventive;
            edits.Changed();
        }
        var rows = config.PartyHighlights;
        if (ImGui.Checkbox("Highlight party names and HP", ref rows)) { config.PartyHighlights = rows; edits.Changed(); }
        config.TankHp = Slider("Tank HP", config.TankHp);
        config.PartyHp = Slider("Other HP (incl. self)", config.PartyHp);
        config.EmergencyHp = Slider("Emergency HP", config.EmergencyHp);
        var group = config.GroupHealing;
        if (ImGui.Checkbox("Suggest AoE heals in either damage mode", ref group)) { config.GroupHealing = group; edits.Changed(); }
        if (group)
        {
            config.GroupHp = Slider("AoE HP", config.GroupHp);
            config.GroupMinimum = Slider("Minimum nearby", config.GroupMinimum, true);
        }
        ImGui.Separator();
        var regen = config.Regeneration;
        var shields = config.Shields;
        if (ImGui.Checkbox("Suggest regeneration", ref regen)) { config.Regeneration = regen; edits.Changed(); }
        if (regen) config.RegenHp = Slider("Regen HP", config.RegenHp);
        if (ImGui.Checkbox("Suggest shields", ref shields)) { config.Shields = shields; edits.Changed(); }
        if (shields) config.ShieldHp = Slider("Shield HP", config.ShieldHp);
        if (regen || shields)
        {
            ImGui.TextDisabled("Applies to tanks and groups at the AoE minimum.");
            int seconds = config.RefreshSeconds;
            ImGui.SetNextItemWidth(155);
            if (ImGui.SliderInt("Refresh remaining", ref seconds, 0, 10, "%d s"))
            { config.RefreshSeconds = seconds; edits.Changed(); }
        }
        if (ImGui.Button("Reset healing thresholds"))
        {
            (config.RegenHp, config.ShieldHp, config.RefreshSeconds) = (90, 85, 3);
            (config.TankHp, config.PartyHp, config.EmergencyHp, config.GroupHp, config.GroupMinimum) = (70, 60, 30, 70, 3);
            edits.Changed();
        }

        Vector4 Color(string label, Vector4 value)
        {
            if (ImGui.ColorEdit4(label, ref value, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) edits.Changed();
            return value;
        }

        int Slider(string label, int value, bool count = false)
        {
            ImGui.SetNextItemWidth(155);
            if (ImGui.SliderInt(label, ref value, count ? 2 : 1, count ? 8 : 100, count ? "%d" : "%d%%"))
                edits.Changed();
            return value;
        }
    }
}
