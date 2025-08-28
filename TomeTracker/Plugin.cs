using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using TomeTracker.Services;
using TomeTracker.Windows;

namespace TomeTracker;

/// <summary>
/// Main plugin class for the Tome Tracker plugin
/// Provides tome tracking functionality for FFXIV crafting and gathering classes
/// </summary>
public sealed class Plugin : IDalamudPlugin
{
    #region Constants
    
    private const string TOME_COMMAND_NAME = "/tometracker";
    
    #endregion
    
    #region Plugin Services
    
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    
    #endregion
    
    #region Fields
    
    public readonly WindowSystem WindowSystem = new("TomeTracker");
    private TomeTrackerWindow? TomeTrackerWindow { get; set; }
    private PlayerDataService? PlayerDataService { get; set; }
    
    #endregion
    
    #region Constructor
    
    public Plugin()
    {
        InitializeServices();
        InitializeWindows();
        RegisterCommands();
        RegisterCallbacks();
        
        Log.Information("Tome Tracker loaded successfully!");
    }
    
    #endregion
    
    #region Public Methods
    
    public void Dispose()
    {
        CleanupWindows();
        CleanupCommands();
    }
    
    #endregion
    
    #region Private Methods - Initialization
    
    private void InitializeServices()
    {
        PlayerDataService = new PlayerDataService(ClientState, DataManager, Log);
    }
    
    private void InitializeWindows()
    {
        TomeTrackerWindow = new TomeTrackerWindow(PlayerDataService!);
        WindowSystem.AddWindow(TomeTrackerWindow);
    }
    
    private void RegisterCommands()
    {
        CommandManager.AddHandler(TOME_COMMAND_NAME, new CommandInfo(OnTomeCommand)
        {
            HelpMessage = "Open the Tome Tracker window"
        });
    }
    
    private void RegisterCallbacks()
    {
        PluginInterface.UiBuilder.Draw += DrawUI;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUI;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUI;
    }
    
    #endregion
    
    #region Private Methods - Cleanup
    
    private void CleanupWindows()
    {
        WindowSystem.RemoveAllWindows();
        TomeTrackerWindow?.Dispose();
    }
    
    private void CleanupCommands()
    {
        CommandManager.RemoveHandler(TOME_COMMAND_NAME);
    }
    
    #endregion
    
    #region Private Methods - Event Handlers
    
    private void OnTomeCommand(string command, string args)
    {
        TomeTrackerWindow?.Toggle();
    }
    
    private void DrawUI() => WindowSystem.Draw();
    
    private void ToggleMainUI() => TomeTrackerWindow?.Toggle();
    
    private void ToggleConfigUI() => TomeTrackerWindow?.Toggle();
    
    #endregion
}
