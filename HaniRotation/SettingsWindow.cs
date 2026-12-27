using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HaniRotation;

internal sealed class SettingsWindow : Window
{
    private readonly Configuration config;
    private readonly Func<string> job;
    private readonly Action save;
    private readonly Func<bool> openUpdates;
    private readonly string version = $"v{typeof(Plugin).Assembly.GetName().Version}";
    private bool updateFailed;
    public SettingsWindow(Configuration config, Func<string> job, Action save, Func<bool> openUpdates) : base("Hani Rotation###HaniRotationSettings")
    {
        this.job = job;
        this.config = config; this.save = save; this.openUpdates = openUpdates;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(340, 140), MaximumSize = new Vector2(650, 700) };
        Flags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.AlwaysAutoResize;
    }
    public override void Draw()
    {
        var enabled = config.Enabled;
        if (ImGui.Checkbox("Show hotbar highlights", ref enabled)) { config.Enabled = enabled; save(); }
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted($"Auto-detect · {job()}");
        if (ImGui.RadioButton("Single Target", !config.Aoe) && config.Aoe) { config.Aoe = false; save(); }
        ImGui.SameLine();
        if (ImGui.RadioButton("AoE (groups)", config.Aoe) && !config.Aoe) { config.Aoe = true; save(); }
        ImGui.TextDisabled(config.Aoe ? "Use against groups of enemies." : "Use against one enemy or a boss.");
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted("Highlights");
        ImGui.BeginGroup();
        var size = config.SizePercent;
        var border = config.BorderPixels;
        var glow = config.GlowPercent;
        ImGui.SetNextItemWidth(155);
        if (ImGui.SliderInt("Size", ref size, 70, 120, "%d%%")) config.SizePercent = size;
        if (ImGui.IsItemDeactivatedAfterEdit()) save();
        ImGui.SetNextItemWidth(155);
        if (ImGui.SliderInt("Border thickness", ref border, 1, 5, "%d px")) config.BorderPixels = border;
        if (ImGui.IsItemDeactivatedAfterEdit()) save();
        ImGui.SetNextItemWidth(155);
        if (ImGui.SliderInt("Glow", ref glow, 0, 100, "%d%%")) config.GlowPercent = glow;
        if (ImGui.IsItemDeactivatedAfterEdit()) save();
        ImGui.EndGroup();
        ImGui.SameLine();
        var pos = ImGui.GetCursorScreenPos() + new Vector2(8);
        ImGui.Dummy(new Vector2(60));
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(pos, pos + new Vector2(44), 0xff322622, 5f);
        HotbarPrototype.DrawHighlight(draw, pos, new Vector2(44), config.Primary, config, ImGui.GetTime());
        var pulse = config.Pulse;
        if (ImGui.Checkbox("Pulse and glimmer", ref pulse)) { config.Pulse = pulse; save(); }
        ImGui.SameLine();
        if (ImGui.Button("Reset sliders")) { config.ResetSliders(); save(); }
        ImGui.Separator();
        ImGui.TextDisabled(version);
        ImGui.SameLine();
        if (ImGui.Button("Open Dalamud updates")) updateFailed = !openUpdates();
        if (updateFailed) ImGui.TextUnformatted("Open /xlplugins to update.");
        ImGui.Spacing();
        if (!ImGui.CollapsingHeader("Highlight colors")) return;
        var primary = config.Primary;
        var secondary = config.Secondary;
        var melee = config.Melee;
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Next action", ref primary, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Primary = primary; save(); }
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Use between actions", ref secondary, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Secondary = secondary; save(); }
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Move closer", ref melee, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Melee = melee; save(); }
        ImGui.Spacing();
        if (ImGui.Button("Reset colors")) { config.Primary = Configuration.DefaultPrimary; config.Secondary = Configuration.DefaultSecondary; config.Melee = Configuration.DefaultMelee; save(); }
    }
}
