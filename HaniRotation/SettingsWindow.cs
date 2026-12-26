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
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(350, 190), MaximumSize = new Vector2(650, 400) };
        Flags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.AlwaysAutoResize;
    }
    public override void Draw()
    {
        var enabled = config.Enabled;
        if (ImGui.Checkbox("Enable Hani Rotation", ref enabled)) { config.Enabled = enabled; save(); }
        ImGui.Spacing();
        var primary = config.Primary;
        var secondary = config.Secondary;
        var melee = config.Melee;
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Primary action", ref primary, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Primary = primary; save(); }
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Secondary action", ref secondary, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Secondary = secondary; save(); }
        ImGui.SetNextItemWidth(125);
        if (ImGui.ColorEdit4("Melee readiness", ref melee, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoAlpha)) { config.Melee = melee; save(); }
        ImGui.Spacing();
        if (ImGui.Button("Reset colors to defaults")) { config.Primary = Configuration.DefaultPrimary; config.Secondary = Configuration.DefaultSecondary; config.Melee = Configuration.DefaultMelee; save(); }
    }
}
