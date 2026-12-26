using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HaniRotation;

internal sealed class SettingsWindow : Window
{
    private readonly Configuration config;
    private readonly Action save;
    public SettingsWindow(Configuration config, Action save) : base("Hani Rotation###HaniRotationSettings")
    {
        this.config = config; this.save = save;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(340, 140), MaximumSize = new Vector2(650, 400) };
        Flags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.AlwaysAutoResize;
    }
    public override void Draw()
    {
        var enabled = config.Enabled;
        if (ImGui.Checkbox("Show hotbar highlights", ref enabled)) { config.Enabled = enabled; save(); }
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextUnformatted("Rotation");
        if (ImGui.RadioButton("Single Target", !config.Aoe) && config.Aoe) { config.Aoe = false; save(); }
        ImGui.SameLine();
        if (ImGui.RadioButton("AoE (groups)", config.Aoe) && !config.Aoe) { config.Aoe = true; save(); }
        ImGui.TextDisabled(config.Aoe ? "Use against groups of enemies." : "Use against one enemy or a boss.");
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
