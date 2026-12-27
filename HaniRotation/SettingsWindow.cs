using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HaniRotation;

internal sealed class SettingsWindow : Window
{
    private readonly Configuration config;
    private readonly Func<string> job;
    private readonly PendingSettings edits;
    private readonly Func<bool> openUpdates;
    private static readonly Version Installed = typeof(Plugin).Assembly.GetName().Version!;
    private readonly UpdateCheck updates;
    private bool updateFailed;
    public SettingsWindow(Configuration config, Func<string> job, Action save, Func<System.Threading.Tasks.Task<Version?>> query, Func<bool> openUpdates) : base("Hani Rotation###HaniRotationSettings")
    {
        this.job = job;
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
    public override void OnClose() => Flush();

    public override void Draw()
    {
        DrawControls();
        if (!ImGui.IsAnyItemActive()) Flush();
    }

    private void DrawControls()
    {
        var enabled = config.Enabled;
        if (ImGui.Checkbox("Show hotbar highlights", ref enabled)) { config.Enabled = enabled; edits.Changed(); }
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted($"Auto-detect · {job()}");
        if (ImGui.RadioButton("Single Target", !config.Aoe) && config.Aoe) { config.Aoe = false; edits.Changed(); }
        ImGui.SameLine();
        if (ImGui.RadioButton("AoE (groups)", config.Aoe) && !config.Aoe) { config.Aoe = true; edits.Changed(); }
        ImGui.TextDisabled(config.Aoe ? "Use against groups of enemies." : "Use against one enemy or a boss.");
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted("Highlights");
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
        if (ImGui.CollapsingHeader("White Mage healing")) DrawHealing();
        if (!ImGui.CollapsingHeader("Highlight colors")) return;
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

    private void DrawHealing()
    {
        var enabled = config.HealingEnabled;
        if (ImGui.Checkbox("Suggest heals", ref enabled)) { config.HealingEnabled = enabled; edits.Changed(); }
        if (!enabled) return;
        ImGui.TextColored(new Heal(0, 0, false).Color, "Yellow · heal");
        ImGui.SameLine();
        ImGui.TextColored(new Heal(0, 0, true).Color, "Red · emergency first");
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
        if (ImGui.Button("Reset healing thresholds"))
        {
            (config.TankHp, config.PartyHp, config.EmergencyHp, config.GroupHp, config.GroupMinimum) = (70, 60, 30, 70, 3);
            edits.Changed();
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
