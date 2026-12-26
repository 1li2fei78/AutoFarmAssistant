namespace AutoFarmAssistant;

/// <summary>Statistics for one automation pass, used for HUD and log messages.</summary>
internal sealed class AutomationResult
{
    public int Locations;
    public int Soils;
    public int GiantCrops;
    public int ProtectedTiles;
    public int Harvested;
    public int Watered;
    public int Planted;
    public int DeadCropsRemoved;
    public int CollectedDrops;
    public int ChestItems;
    public int ChestFullFallbacks;
    public int InventoryFullSkips;
    public int Errors;
}
