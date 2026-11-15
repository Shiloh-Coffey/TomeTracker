using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace TomeTracker.Services;

/// <summary>
/// Service for managing player tome data and unlock status
/// Uses direct game state access for accurate information
/// </summary>
public class PlayerDataService
{
    #region Constants
    
    private const byte MASTER_RECIPE_FILTER_GROUP = 23;
    private const byte FOLKLORE_FILTER_GROUP = 30;
    
    // ItemAction.Action.RowId. These are Dalamud's ItemActionAction values
    // (SecretRecipeBook = 2136 = 0x858, FolkloreTome = 4107 = 0x100B).
    // The old unnamed constants were the same two numbers; 0x100B is the folklore action.
    // Checked against current Lumina Item rows (xivapi schema e773c41, game version a72e645):
    //   Master Carpenter XII (item 46314): Action.RowId 2136, Action.Name "Master Recipe Book", FilterGroup 23
    //   Tome of Geological Folklore - Yok Tural (item 43878): Action.RowId 4107, FilterGroup 30
    // The same 4107 / FilterGroup 30 pair is on all nine Dawntrail folklore tomes (items 43878-43886).
    private const uint ITEM_ACTION_SECRET_RECIPE_BOOK = 2136;
    private const uint ITEM_ACTION_FOLKLORE_TOME = 4107;
    
    #endregion
    
    #region Fields
    
    private readonly IClientState _clientState;
    private readonly IDataManager _dataManager;
    private readonly IPluginLog _log;
    
    private readonly List<string> _craftingClasses = new()
    {
        "Carpenter", "Blacksmith", "Armorer", "Goldsmith", 
        "Leatherworker", "Weaver", "Alchemist", "Culinarian"
    };
    
    #endregion
    
    #region Constructor
    
    public PlayerDataService(IClientState clientState, IDataManager dataManager, IPluginLog log)
    {
        _clientState = clientState;
        _dataManager = dataManager;
        _log = log;
    }
    
    #endregion
    
    #region Public Methods
    
    /// <summary>
    /// Gets all tomes from the game's data using direct Excel sheet access
    /// </summary>
    public List<GameTomeEntry> GetAllTomes()
    {
        try
        {
            _log.Information("Loading all tomes from game data...");
            
            var items = _dataManager.GetExcelSheet<Item>();
            if (items == null)
            {
                _log.Warning("Item sheet not available from DataManager");
                return new List<GameTomeEntry>();
            }
            
            _log.Information($"Item sheet loaded with {items.Count()} items");
            
            var tomes = new List<GameTomeEntry>();
            
            foreach (var item in items)
            {
                try
                {
                    if (IsTomeItem(item))
                    {
                        var tomeEntry = CreateTomeEntry(item);
                        if (tomeEntry != null)
                        {
                            tomes.Add(tomeEntry);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _log.Debug($"Skipping item {item.RowId} due to error: {ex.Message}");
                }
            }
            
            _log.Information($"Found {tomes.Count} valid tomes");
            return tomes;
        }
        catch (Exception ex)
        {
            _log.Error($"Error loading tomes: {ex.Message}");
            return new List<GameTomeEntry>();
        }
    }
    
    /// <summary>
    /// Checks if a tome is unlocked using direct game state access
    /// </summary>
    public unsafe bool IsTomeUnlocked(GameTomeEntry tome)
    {
        try
        {
            _log.Information($"Checking unlock status for tome: {tome.Name} (ID: {tome.Id}, Type: {tome.TomeType})");
            
            var playerState = PlayerState.Instance();
            if (playerState == null)
            {
                _log.Warning("PlayerState.Instance() returned null");
                return false;
            }
            
            // TomeType is chosen from the action id, so each id stays on its own unlock call.
            bool isUnlocked = tome.TomeType switch
            {
                TomeType.MasterRecipe => playerState->IsSecretRecipeBookUnlocked(tome.Id),
                TomeType.Folklore => playerState->IsFolkloreBookUnlocked(tome.Id),
                _ => false
            };
            
            _log.Information($"Tome '{tome.Name}' (ID: {tome.Id}) - Unlocked: {isUnlocked}");
            return isUnlocked;
        }
        catch (Exception ex)
        {
            _log.Error($"Error checking tome unlock status for '{tome.Name}': {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Gets tomes filtered by class name
    /// </summary>
    public List<GameTomeEntry> GetTomesByClass(string className, List<GameTomeEntry> allTomes)
    {
        try
        {
            var classTomes = allTomes.Where(tome => IsTomeForClass(tome, className)).ToList();
            _log.Information($"Found {classTomes.Count} tomes for class: {className}");
            return classTomes;
        }
        catch (Exception ex)
        {
            _log.Error($"Error getting tomes by class '{className}': {ex.Message}");
            return new List<GameTomeEntry>();
        }
    }
    
    #endregion
    
    #region Private Methods - Tome Detection
    
    /// <summary>
    /// Checks if an item is a tome by examining its properties
    /// </summary>
    private bool IsTomeItem(Item item) => ClassifyTome(item) != null;
    
    /// <summary>
    /// Maps an item to a tome category from its ItemAction, requiring the matching filter group.
    /// Action 2136 is a master recipe book and is unlocked with IsSecretRecipeBookUnlocked.
    /// Action 4107 is a folklore tome and is unlocked with IsFolkloreBookUnlocked.
    /// </summary>
    private TomeType? ClassifyTome(Item item)
    {
        try
        {
            if (item.ItemAction.RowId == 0 || item.ItemAction.Value.Data.Count == 0)
                return null;

            var actionId = item.ItemAction.Value.Action.RowId;
            var filterGroup = item.FilterGroup;

            if (actionId == ITEM_ACTION_SECRET_RECIPE_BOOK && filterGroup == MASTER_RECIPE_FILTER_GROUP)
                return TomeType.MasterRecipe;

            if (actionId == ITEM_ACTION_FOLKLORE_TOME && filterGroup == FOLKLORE_FILTER_GROUP)
                return TomeType.Folklore;

            return null;
        }
        catch
        {
            return null;
        }
    }
    
    /// <summary>
    /// Creates a tome entry from a game item
    /// </summary>
    private GameTomeEntry? CreateTomeEntry(Item item)
    {
        try
        {
            var tomeType = ClassifyTome(item);
            if (tomeType == null) return null;

            var unlockId = item.ItemAction.Value.Data[0];
            var filterGroup = item.FilterGroup;
            
            var tomeEntry = new GameTomeEntry
            {
                Id = unlockId,
                ItemId = item.RowId,
                Name = item.Name.ToString(),
                FilterGroup = filterGroup,
                TomeType = tomeType.Value,
                IconId = item.Icon
            };
            
            _log.Debug($"Created tome entry: {tomeEntry.Name} (ID: {tomeEntry.Id}, Type: {tomeEntry.TomeType})");
            return tomeEntry;
        }
        catch (Exception ex)
        {
            _log.Debug($"Error creating tome entry for item {item.RowId}: {ex.Message}");
            return null;
        }
    }
    
    #endregion
    
    #region Private Methods - Class Filtering
    
    /// <summary>
    /// Determines if a tome belongs to a specific class
    /// </summary>
    private bool IsTomeForClass(GameTomeEntry tome, string className)
    {
        return tome.TomeType switch
        {
            TomeType.Folklore => IsFolkloreTomeForClass(tome, className),
            TomeType.MasterRecipe => IsMasterTomeForClass(tome, className),
            _ => false
        };
    }
    
    /// <summary>
    /// Determines if a Folklore tome is for a specific gathering class
    /// </summary>
    private bool IsFolkloreTomeForClass(GameTomeEntry tome, string className)
    {
        return className switch
        {
            "Miner" => tome.Name.Contains("Geological"),
            "Botanist" => tome.Name.Contains("Botanical"),
            "Fisher" => tome.Name.Contains("Ichthyological"),
            _ => false
        };
    }
    
    /// <summary>
    /// Determines if a Master Recipe tome contains recipes for a specific crafting class
    /// </summary>
    private bool IsMasterTomeForClass(GameTomeEntry tome, string className)
    {
        try
        {
            var tomeName = tome.Name.ToLowerInvariant();
            
            var classKeywords = className.ToLowerInvariant() switch
            {
                "carpenter" => new[] { "carpenter", "woodworking" },
                "blacksmith" => new[] { "blacksmith", "metalworking" },
                "armorer" => new[] { "armorer", "armor" },
                "goldsmith" => new[] { "goldsmith", "jewelry" },
                "leatherworker" => new[] { "leatherworker", "leather" },
                "weaver" => new[] { "weaver", "cloth" },
                "alchemist" => new[] { "alchemist", "alchemy" },
                "culinarian" => new[] { "culinarian", "cooking" },
                _ => Array.Empty<string>()
            };
            
            if (classKeywords.Length == 0) return false;
            
            var isRelevant = classKeywords.Any(keyword => tomeName.Contains(keyword));
            
            if (!isRelevant)
            {
                _log.Debug($"Master Recipe Tome '{tome.Name}' - No specific class indicators found, treating as general");
            }
            
            return isRelevant;
        }
        catch (Exception ex)
        {
            _log.Error($"Error checking if Master Recipe tome '{tome.Name}' is for class '{className}': {ex.Message}");
            return false;
        }
    }
    
    #endregion
}

#region Data Models

/// <summary>
/// Represents a tome entry loaded directly from the game data
/// </summary>
public class GameTomeEntry
{
    public uint Id { get; set; }           // The unlock ID (from ItemAction.Data[0])
    public uint ItemId { get; set; }       // The item ID (from RowId)
    public string Name { get; set; } = ""; // The tome name
    public uint FilterGroup { get; set; }  // The filter group (23 for Master, 30 for Folklore)
    public TomeType TomeType { get; set; } // The type of tome
    public uint IconId { get; set; }       // The icon ID
}

/// <summary>
/// The type of tome
/// </summary>
public enum TomeType
{
    MasterRecipe,
    Folklore
}

#endregion
