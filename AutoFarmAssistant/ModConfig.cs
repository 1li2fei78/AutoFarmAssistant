using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace AutoFarmAssistant;

/// <summary>The mod settings saved in config.json.</summary>
public sealed class ModConfig
{
    /// <summary>The keybinding that starts the automation loop. Default F8.</summary>
    public KeybindList StartKeybind { get; set; } = new(SButton.F8);

    /// <summary>The keybinding that stops the automation loop. Default F9.</summary>
    public KeybindList StopKeybind { get; set; } = new(SButton.F9);

    /// <summary>The keybinding that opens the built-in settings page. Default F10.</summary>
    public KeybindList SettingsKeybind { get; set; } = new(SButton.F10);

    /// <summary>The keybinding that toggles auto fishing after the rod is cast. Default F7.</summary>
    public KeybindList FishingKeybind { get; set; } = new(SButton.F7);

    /// <summary>When the inventory is full, whether surplus harvest items go into a nearby chest instead of pausing harvest.</summary>
    public bool ChestOverflowEnabled { get; set; } = true;

    /// <summary>Search radius in pixels when looking for a chest to receive surplus items. Clamped to 64..2048.</summary>
    public int ChestSearchRadius { get; set; } = 640;

    /// <summary>Whether to automatically start the loop when the in-game clock reaches <see cref="ScheduleTime"/>.</summary>
    public bool ScheduleEnabled { get; set; } = false;

    /// <summary>The in-game time (military format, e.g. 1200 for 12:00) that triggers the loop. Clamped to 600..2550.</summary>
    public int ScheduleTime { get; set; } = 1200;

    /// <summary>How often the automation loop runs, in milliseconds. Clamped to 100..10000.</summary>
    public int IntervalMilliseconds { get; set; } = 500;

    /// <summary>The maximum number of actions in one pass; 0 means unlimited. Prevents a huge farm from freezing the game.</summary>
    public int MaxActionsPerPass { get; set; } = 250;

    /// <summary>Whether to harvest mature crops. Giant crops are always protected regardless of this setting.</summary>
    public bool HarvestCrops { get; set; } = true;

    /// <summary>Whether to water dry crops (including crops planted in the same pass).</summary>
    public bool WaterCrops { get; set; } = true;

    /// <summary>Whether to replant empty tilled soil with seeds from the player's inventory.</summary>
    public bool PlantSeeds { get; set; } = true;

    /// <summary>Whether to clear dead crops and replant that soil when possible.</summary>
    public bool ReplaceDeadCrops { get; set; } = true;

    /// <summary>Whether to also process garden pots in the selected locations.</summary>
    public bool IncludeGardenPots { get; set; } = true;

    /// <summary>
    /// Extra location names to process, in addition to farms, greenhouses, and locations whose
    /// Data/CanPlantHere is true. For example: ["FarmHouse", "Shed"].
    /// </summary>
    public string[] ExtraLocationNames { get; set; } = new string[0];

    /// <summary>
    /// If set, only this seed is planted. Use the unqualified item ID (like "472") or qualified
    /// ID (like "(O)472"). Leave blank to automatically use any plantable seed in inventory.
    /// </summary>
    public string PreferredSeedItemId { get; set; } = "";

    /// <summary>Whether to show HUD messages when starting, stopping, or when inventory is full.</summary>
    public bool ShowHudMessages { get; set; } = true;

    /// <summary>Whether to write a short debug summary to the SMAPI log after each pass.</summary>
    public bool VerboseLogging { get; set; } = false;
}
