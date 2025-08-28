using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using TomeTracker.Services;

namespace TomeTracker.Windows;

/// <summary>
/// Main window for tracking crafting and gathering tome progress
/// </summary>
public class TomeTrackerWindow : Window, IDisposable
{
    #region Constants
    
    private const float WINDOW_WIDTH = 800f;
    private const float WINDOW_HEIGHT = 600f;
    private const float DOT_SIZE = 8f;
    private const float DOT_OFFSET = 20f;
    private const float STATUS_RIGHT_MARGIN = 20f;
    
    #endregion
    
    #region Fields
    
    private readonly PlayerDataService _playerDataService;
    
    private readonly List<string> _craftingClasses = new()
    {
        "Carpenter", "Blacksmith", "Armorer", "Goldsmith", 
        "Leatherworker", "Weaver", "Alchemist", "Culinarian"
    };
    
    private readonly List<string> _gatheringClasses = new()
    {
        "Miner", "Botanist", "Fisher"
    };
    
    private string _selectedClass = "Carpenter";
    private List<GameTomeEntry> _allTomes = new();
    private List<GameTomeEntry> _currentClassTomes = new();
    private bool _isLoading = false;
    private bool _hasLoadedTomes = false;
    
    #endregion
    
    #region Constructor
    
    public TomeTrackerWindow(PlayerDataService playerDataService) : base("Tome Tracker")
    {
        _playerDataService = playerDataService;
        Size = new Vector2(WINDOW_WIDTH, WINDOW_HEIGHT);
        SizeCondition = ImGuiCond.FirstUseEver;
    }
    
    #endregion
    
    #region Public Methods
    
    public override void Draw()
    {
        try
        {
            // Auto-load tomes on first open
            if (!_hasLoadedTomes && !_isLoading)
            {
                LoadTomesFromGame();
            }
            
            DrawHeader();
            
            if (_isLoading)
            {
                DrawLoadingScreen();
                return;
            }
            
            if (_allTomes.Count == 0)
            {
                DrawEmptyState();
                return;
            }
            
            DrawMainContent();
        }
        catch (Exception ex)
        {
            DrawErrorState(ex.Message);
        }
    }
    
    public void Dispose()
    {
        // Cleanup if needed
    }
    
    #endregion
    
    #region Private Methods - Header and Navigation
    
    private void DrawHeader()
    {
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 8);
        
        // Main title
        var titleSize = ImGui.CalcTextSize("Tome Tracker");
        var centerX = (ImGui.GetWindowWidth() - titleSize.X) / 2;
        ImGui.SetCursorPosX(centerX);
        ImGui.TextColored(ImGuiColors.ParsedBlue, "Tome Tracker");
        
        // Subtitle
        ImGui.Spacing();
        var subtitleSize = ImGui.CalcTextSize("Track your crafting and gathering tome progress");
        var subtitleCenterX = (ImGui.GetWindowWidth() - subtitleSize.X) / 2;
        ImGui.SetCursorPosX(subtitleCenterX);
        ImGui.TextColored(ImGuiColors.DalamudGrey, "Track your crafting and gathering tome progress");
        
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
    }
    
    private void DrawClassSelector()
    {
        // Current class display
        ImGui.TextColored(ImGuiColors.DalamudWhite, "Class:");
        ImGui.SameLine();
        
        var classIcon = GetClassIcon(_selectedClass);
        ImGui.TextColored(ImGuiColors.ParsedBlue, $"{classIcon} {_selectedClass}");
        ImGui.SameLine();
        ImGui.TextColored(ImGuiColors.DalamudGrey, $"({_currentClassTomes.Count} tomes)");
        
        ImGui.Spacing();
        
        // Class selection dropdown
        if (ImGui.BeginCombo("###ClassSelector", "Change Class"))
        {
            if (ImGui.BeginMenu("Crafting"))
            {
                foreach (var className in _craftingClasses)
                {
                    var icon = GetClassIcon(className);
                    if (ImGui.MenuItem($"{icon} {className}"))
                    {
                        _selectedClass = className;
                        UpdateCurrentClassTomes();
                    }
                }
                ImGui.EndMenu();
            }
            
            if (ImGui.BeginMenu("Gathering"))
            {
                foreach (var className in _gatheringClasses)
                {
                    var icon = GetClassIcon(className);
                    if (ImGui.MenuItem($"{icon} {className}"))
                    {
                        _selectedClass = className;
                        UpdateCurrentClassTomes();
                    }
                }
                ImGui.EndMenu();
            }
            
            ImGui.EndCombo();
        }
        
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
    }
    
    #endregion
    
    #region Private Methods - Content Display
    
    private void DrawMainContent()
    {
        DrawClassSelector();
        ImGui.Spacing();
        
        if (ImGui.BeginChild("###Content", new Vector2(0, 0), true))
        {
            DrawTomeList();
            ImGui.EndChild();
        }
    }
    
    private void DrawTomeList()
    {
        if (_currentClassTomes.Count == 0)
        {
            DrawEmptyClassState();
            return;
        }
        
        // Group tomes by type
        var masterTomes = _currentClassTomes.Where(t => t.TomeType == TomeType.MasterRecipe).ToList();
        var folkloreTomes = _currentClassTomes.Where(t => t.TomeType == TomeType.Folklore).ToList();
        
        // Draw Master Recipe Tomes
        if (masterTomes.Count > 0)
        {
            DrawTomeSection("Master Recipe Tomes", masterTomes, ImGui.ColorConvertFloat4ToU32(ImGuiColors.DalamudOrange));
            ImGui.Spacing();
        }
        
        // Draw Folklore Tomes
        if (folkloreTomes.Count > 0)
        {
            DrawTomeSection("Folklore Tomes", folkloreTomes, ImGui.ColorConvertFloat4ToU32(ImGuiColors.ParsedBlue));
        }
    }
    
    private void DrawTomeSection(string title, List<GameTomeEntry> tomes, uint titleColor)
    {
        ImGui.TextColored(ImGuiColors.ParsedBlue, title);
        ImGui.SameLine();
        ImGui.TextColored(ImGuiColors.DalamudGrey, $"({tomes.Count})");
        ImGui.Spacing();
        
        foreach (var tome in tomes.OrderBy(t => t.Name))
        {
            DrawTomeEntry(tome);
        }
        
        ImGui.Spacing();
    }
    
    private void DrawTomeEntry(GameTomeEntry tome)
    {
        var isUnlocked = _playerDataService.IsTomeUnlocked(tome);
        var statusColor = isUnlocked ? ImGuiColors.ParsedGreen : ImGuiColors.DalamudRed;
        var statusText = isUnlocked ? "UNLOCKED" : "LOCKED";
        
        // Status indicator dot
        var dotY = ImGui.GetCursorPosY() + 4;
        ImGui.GetWindowDrawList().AddCircleFilled(
            new Vector2(ImGui.GetCursorPosX() + DOT_SIZE/2, dotY + DOT_SIZE/2),
            DOT_SIZE/2,
            ImGui.ColorConvertFloat4ToU32(statusColor)
        );
        
        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + DOT_OFFSET);
        
        // Tome name
        ImGui.TextColored(ImGuiColors.DalamudWhite, tome.Name);
        
        // Status text (right-aligned)
        var statusSize = ImGui.CalcTextSize(statusText);
        var rightAlignX = ImGui.GetWindowWidth() - statusSize.X - STATUS_RIGHT_MARGIN;
        ImGui.SameLine();
        ImGui.SetCursorPosX(rightAlignX);
        ImGui.TextColored(statusColor, statusText);
        
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        
        // Tooltip
        if (ImGui.IsItemHovered())
        {
            DrawTomeTooltip(tome, statusColor, statusText);
        }
    }
    
    private void DrawTomeTooltip(GameTomeEntry tome, Vector4 statusColor, string statusText)
    {
        ImGui.BeginTooltip();
        ImGui.TextColored(ImGuiColors.ParsedBlue, "Tome Details");
        ImGui.Separator();
        ImGui.Text($"ID: {tome.Id}");
        ImGui.Text($"Type: {tome.TomeType}");
        ImGui.TextColored(statusColor, $"Status: {statusText}");
        ImGui.EndTooltip();
    }
    
    #endregion
    
    #region Private Methods - State Management
    
    private void LoadTomesFromGame()
    {
        try
        {
            _isLoading = true;
            _allTomes = _playerDataService.GetAllTomes();
            UpdateCurrentClassTomes();
            _isLoading = false;
            _hasLoadedTomes = true;
        }
        catch (Exception)
        {
            _isLoading = false;
            throw;
        }
    }
    
    private void UpdateCurrentClassTomes()
    {
        if (_allTomes.Count > 0)
        {
            _currentClassTomes = _playerDataService.GetTomesByClass(_selectedClass, _allTomes);
        }
    }
    
    #endregion
    
    #region Private Methods - UI States
    
    private void DrawLoadingScreen()
    {
        var centerX = ImGui.GetWindowWidth() / 2 - 80;
        ImGui.SetCursorPosX(centerX);
        
        ImGui.TextColored(ImGuiColors.ParsedBlue, "Loading tomes...");
        
        ImGui.Spacing();
        ImGui.SetCursorPosX(centerX);
        ImGui.TextColored(ImGuiColors.DalamudGrey, "Please wait");
    }
    
    private void DrawEmptyState()
    {
        var centerX = ImGui.GetWindowWidth() / 2 - 100;
        ImGui.SetCursorPosX(centerX);
        
        ImGui.TextColored(ImGuiColors.ParsedBlue, "No tomes loaded");
        
        ImGui.Spacing();
        ImGui.SetCursorPosX(centerX - 30);
        
        if (ImGui.Button("Load Tomes", new Vector2(120, 25)))
        {
            LoadTomesFromGame();
        }
    }
    
    private void DrawEmptyClassState()
    {
        var centerX = ImGui.GetWindowWidth() / 2 - 100;
        ImGui.SetCursorPosX(centerX);
        
        ImGui.TextColored(ImGuiColors.DalamudGrey, "No tomes found for this class");
        
        ImGui.Spacing();
        ImGui.SetCursorPosX(centerX);
        ImGui.TextColored(ImGuiColors.DalamudGrey, "Try selecting a different class or check if tomes are loaded");
    }
    
    private void DrawErrorState(string errorMessage)
    {
        var centerX = ImGui.GetWindowWidth() / 2 - 100;
        ImGui.SetCursorPosX(centerX);
        
        ImGui.TextColored(ImGuiColors.DalamudRed, "Error occurred");
        ImGui.Spacing();
        ImGui.SetCursorPosX(centerX);
        ImGui.TextColored(ImGuiColors.DalamudRed, errorMessage);
    }
    
    #endregion
    
    #region Private Methods - Utilities
    
    private string GetClassIcon(string className)
    {
        return className switch
        {
            "Carpenter" => "",
            "Blacksmith" => "",
            "Armorer" => "",
            "Goldsmith" => "",
            "Leatherworker" => "",
            "Weaver" => "",
            "Alchemist" => "",
            "Culinarian" => "",
            "Miner" => "",
            "Botanist" => "",
            "Fisher" => "",
            _ => ""
        };
    }
    
    #endregion
}
