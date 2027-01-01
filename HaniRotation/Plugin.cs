using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Interface.Windowing;

namespace HaniRotation;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] private static IDalamudPluginInterface Pi { get; set; } = null!;
    [PluginService] private static ICommandManager Commands { get; set; } = null!;
    [PluginService] private static IGameGui GameGui { get; set; } = null!;
    private readonly GapReports reports = new();
    private readonly WindowSystem windows = new("HaniRotation");
    private readonly SettingsWindow settings;
    private readonly HotbarPrototype hotbar;
    private readonly Configuration config;
    private bool commandRegistered;

    public Plugin(IObjectTable objects, ITargetManager targets, IJobGauges gauges, IClientState client, IPlayerState player, IBuddyList buddies, IDataManager data)
    {
        config = Pi.GetPluginConfig() as Configuration ?? new Configuration();
        var state = new CombatState(objects, targets, gauges, client, player, buddies);
        settings = new SettingsWindow(config, reports, () => Jobs.Name(state.Job) +
            (state.InPvp ? " · PvP" + (config.Enabled && config.DamageDiagnostics ? "\n" + state.Diagnostic : "") : config.Enabled && config.DamageDiagnostics ? "\n" + state.Diagnostic +
                (state.LastSupport.Length > 0 ? "\n" + state.LastSupport : "") +
                (reports.LastIncident.Length > 0 ? "\nLast incident · " + reports.LastIncident : "") +
                (state.LastRangeMismatch.Length > 0 ? "\nLast range mismatch · " + state.LastRangeMismatch : "") +
                (state.LastGap.Length > 0 ? "\nLast gap · " + state.LastGap : "") : "") +
            (state.Job == JobId.Gunbreaker ? "\nLast weave: " + state.ZoneTrace + $"\nVisible matches at last Zone prompt: {state.ZoneSlots}" : ""), () => Pi.SavePluginConfig(config),
            async () => (await Pi.CheckForUpdateAsync().ConfigureAwait(false))?.Version,
            () => Pi.OpenPluginInstallerTo(Dalamud.Interface.PluginInstallerOpenKind.UpdateablePlugins, "Hani Rotation"));
        hotbar = new HotbarPrototype(GameGui, config, state, reports, new HealingOverlay(GameGui, objects, gauges, player, client, buddies, config),
            new MitigationOverlay(objects, targets, gauges, client, player, data, config));
        windows.AddWindow(settings);
        commandRegistered = Commands.AddHandler("/hanirotation", new CommandInfo(OnCommand) { HelpMessage = "Open Hani Rotation settings." });
        Pi.UiBuilder.Draw += Draw;
        Pi.UiBuilder.OpenConfigUi += OpenSettings;
    }

    private void OnCommand(string command, string args) => settings.Toggle();
    private void OpenSettings() => settings.IsOpen = true;
    private void Draw() { hotbar.Draw(); windows.Draw(); settings.DrawEsuna(hotbar.EsunaTarget); }
    public void Dispose()
    {
        Pi.UiBuilder.Draw -= Draw;
        Pi.UiBuilder.OpenConfigUi -= OpenSettings;
        if (commandRegistered)
        {
            Commands.RemoveHandler("/hanirotation");
            commandRegistered = false;
        }
        windows.RemoveAllWindows();
        reports.Dispose();
        settings.Flush();
    }
}
