using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace AutoFarmAssistant;

/// <summary>
/// Scans farmable locations and performs planting, watering, and harvesting actions.
/// Giant crops are detected and their footprint is always protected.
/// </summary>
internal sealed class FarmAutomation
{
    private readonly ModEntry mod;
    private readonly ModConfig config;
    private int actionsThisPass;
    private int loggedErrors;

    public FarmAutomation(ModEntry mod, ModConfig config)
    {
        this.mod = mod;
        this.config = config;
    }

    /// <summary>Run one automation pass across all eligible locations.</summary>
    public AutomationResult RunPass()
    {
        AutomationResult result = new AutomationResult();
        this.actionsThisPass = 0;

        bool originalCanMove = Game1.player?.canMove ?? true;
        try
        {
            List<GameLocation> locations = this.GetLocations().ToList();
            result.Locations = locations.Count;

            List<SeedCandidate> seeds = this.BuildSeedCandidates();

            foreach (GameLocation location in locations)
            {
                if (this.IsActionLimitReached())
                    break;

                HashSet<Vector2> giantTiles = this.GetGiantTiles(location, out int giantCount);
                result.GiantCrops += giantCount;

                List<SoilTarget> soils = this.GetSoilTargets(location);
                result.Soils += soils.Count;

                foreach (SoilTarget soil in soils)
                {
                    if (this.IsActionLimitReached())
                        break;

                    if (giantTiles.Contains(soil.Tile))
                    {
                        result.ProtectedTiles++;
                        continue;
                    }

                    try
                    {
                        this.ProcessSoil(location, soil, seeds, result);
                    }
                    catch (Exception ex)
                    {
                        result.Errors++;
                        string message =
                            $"Error at {location.Name} tile ({soil.Tile.X},{soil.Tile.Y}): {ex.Message}";
                        if (this.loggedErrors < 5)
                        {
                            this.loggedErrors++;
                            this.mod.Log(message, LogLevel.Error);
                        }
                        else
                        {
                            this.mod.Log(message, LogLevel.Trace);
                        }
                    }
                }
            }
        }
        finally
        {
            if (originalCanMove && Game1.player != null)
                Game1.player.canMove = true;
        }

        return result;
    }

    /// <summary>Get the locations the automation should process.</summary>
    private IEnumerable<GameLocation> GetLocations()
    {
        HashSet<string> extra = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in this.config.ExtraLocationNames ?? Array.Empty<string>())
        {
            string trimmed = name.Trim();
            if (trimmed.Length > 0)
                extra.Add(trimmed);
        }

        foreach (GameLocation location in Game1.locations)
        {
            if (location == null)
                continue;

            bool canPlantHere = false;
            try
            {
                canPlantHere = location.GetData()?.CanPlantHere == true;
            }
            catch
            {
                // Location data not available; fall back to the other checks.
            }

            if (location.IsFarm || location.IsGreenhouse || canPlantHere
                || extra.Contains(location.Name) || extra.Contains(location.NameOrUniqueName))
            {
                yield return location;
            }
        }
    }

    /// <summary>
    /// Build the protected tile set for all giant crops in a location. A giant crop is a
    /// <see cref="GiantCrop"/> resource clump covering width x height tiles from its tile.
    /// </summary>
    private HashSet<Vector2> GetGiantTiles(GameLocation location, out int giantCropCount)
    {
        HashSet<Vector2> tiles = new HashSet<Vector2>();
        giantCropCount = 0;

        foreach (ResourceClump clump in location.resourceClumps)
        {
            if (clump is not GiantCrop giant)
                continue;

            giantCropCount++;
            int x0 = (int)giant.Tile.X;
            int y0 = (int)giant.Tile.Y;
            int width = Math.Max(1, giant.width.Value);
            int height = Math.Max(1, giant.height.Value);

            for (int dx = 0; dx < width; dx++)
            {
                for (int dy = 0; dy < height; dy++)
                {
                    tiles.Add(new Vector2(x0 + dx, y0 + dy));
                }
            }
        }

        return tiles;
    }

    /// <summary>Get all tilled soil targets: normal dirt plus garden pot dirt.</summary>
    private List<SoilTarget> GetSoilTargets(GameLocation location)
    {
        List<SoilTarget> targets = new List<SoilTarget>();
        HashSet<HoeDirt> seen = new HashSet<HoeDirt>();

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in location.terrainFeatures.Pairs)
        {
            if (pair.Value is HoeDirt dirt && seen.Add(dirt))
                targets.Add(new SoilTarget(pair.Key, dirt, null));
        }

        if (this.config.IncludeGardenPots)
        {
            foreach (KeyValuePair<Vector2, SObject> pair in location.objects.Pairs)
            {
                if (pair.Value is IndoorPot pot
                    && pot.hoeDirt.Value is HoeDirt dirt
                    && pot.bush.Value == null
                    && seen.Add(dirt))
                {
                    targets.Add(new SoilTarget(pair.Key, dirt, pot));
                }
            }
        }

        return targets;
    }

    /// <summary>Process one soil tile: clear dead crops, harvest, plant, then water.</summary>
    private void ProcessSoil(
        GameLocation location,
        SoilTarget soil,
        List<SeedCandidate> seeds,
        AutomationResult result)
    {
        HoeDirt dirt = soil.Dirt;

        if (dirt.state.Value == HoeDirt.invisible)
            return;

        if (!soil.IsGardenPot && this.HasBlockingObject(location, soil.Tile))
            return;

        Crop? crop = dirt.crop;

        // Clear dead crops so the soil can be reused.
        if (crop != null && crop.dead.Value && this.config.ReplaceDeadCrops)
        {
            if (!this.TakeAction())
                return;

            dirt.destroyCrop(showAnimation: false);
            result.DeadCropsRemoved++;
            crop = null;
        }

        // Harvest mature crops. Giant crop tiles never reach this code.
        if (crop != null
            && this.config.HarvestCrops
            && !crop.dead.Value
            && !crop.IsErrorCrop()
            && dirt.readyForHarvest())
        {
            this.TryHarvest(location, soil, crop, result);
            crop = dirt.crop;
        }

        // Replant empty soil with seeds from the player's inventory.
        if (this.config.PlantSeeds && dirt.crop == null)
            this.TryPlant(location, soil, seeds, result);

        // Water anything that still needs water (including newly planted crops).
        crop = dirt.crop;
        if (crop != null
            && this.config.WaterCrops
            && !crop.dead.Value
            && !crop.IsErrorCrop()
            && dirt.needsWatering()
            && !dirt.isWatered())
        {
            if (!this.TakeAction())
                return;

            if (soil.Pot != null)
                soil.Pot.Water();
            else
            {
                dirt.state.Value = HoeDirt.watered;
                dirt.updateNeighbors();
            }

            result.Watered++;
        }
    }

    /// <summary>Whether an object (sprinkler, chest, etc.) occupies a normal soil tile.</summary>
    private bool HasBlockingObject(GameLocation location, Vector2 tile)
    {
        return location.objects.TryGetValue(tile, out SObject? obj) && obj is not IndoorPot;
    }

    /// <summary>
    /// Harvest one crop using the game's own logic, then vacuum up the drops it spawned so
    /// everything lands in the player's inventory (or a nearby chest when the inventory is
    /// full) regardless of where the player is.
    /// </summary>
    private void TryHarvest(GameLocation location, SoilTarget soil, Crop crop, AutomationResult result)
    {
        if (!this.TakeAction())
            return;

        bool canAccept = this.CanAcceptHarvest(crop);
        // Find an overflow chest whenever chest overflow is enabled, not only when the main
        // harvest item does not fit. Extra yields / scythe-harvested crops create debris even
        // when the main item fits; every overflowing item must still reach the chest.
        Chest? chest = this.config.ChestOverflowEnabled
            ? this.FindNearestChest(location, soil.Tile)
            : null;

        if (!canAccept && chest == null)
        {
            // Inventory is full and there is no reachable chest: pause harvest.
            result.InventoryFullSkips++;
            return;
        }

        GameLocation? playerLocation = Game1.currentLocation ?? Game1.player.currentLocation;
        int playerDebrisBefore = playerLocation?.debris.Count ?? 0;
        int targetDebrisBefore = location.debris.Count;

        bool success;
        try
        {
            bool isScythe = crop.GetHarvestMethod() == HarvestMethod.Scythe;
            // When the main item can't be accepted, force the debris path so every produced
            // item can be collected by us and forwarded to the chest. Scythe crops always use
            // the debris path. Extra yields from normal crops are debris too and will be
            // forwarded to the chest by CollectRange when the inventory is full.
            bool forceDebris = (!canAccept && chest != null) || isScythe;
            success = crop.harvest(
                (int)soil.Tile.X,
                (int)soil.Tile.Y,
                soil.Dirt,
                null,
                forceDebris
            );

            // Safety net: if the pre-check said the main item fits but the game could not
            // accept it, retry through the forced-debris path so the chest can still take it.
            if (!success && chest != null && !forceDebris)
            {
                success = crop.harvest(
                    (int)soil.Tile.X,
                    (int)soil.Tile.Y,
                    soil.Dirt,
                    null,
                    true
                );
            }
        }
        catch (Exception ex)
        {
            this.mod.Log(
                $"Harvest failed at ({soil.Tile.X},{soil.Tile.Y}): {ex.Message}",
                LogLevel.Warn
            );
            return;
        }

        if (!success)
            return;

        this.CollectNewDebris(playerLocation, location, playerDebrisBefore, targetDebrisBefore, chest, result);

        if (!crop.RegrowsAfterHarvest())
            soil.Dirt.destroyCrop(showAnimation: false);

        result.Harvested++;
    }

    /// <summary>Whether the player's inventory can accept at least one of this crop's harvest items.</summary>
    private bool CanAcceptHarvest(Crop crop)
    {
        string id = crop.forageCrop.Value ? "(O)399" : crop.indexOfHarvest.Value;
        if (string.IsNullOrWhiteSpace(id))
            return true;

        try
        {
            Item preview = ItemRegistry.Create(id);
            return Game1.player.couldInventoryAcceptThisItem(preview);
        }
        catch
        {
            return true;
        }
    }

    /// <summary>
    /// Collect debris items created by the harvest into the player's inventory. Items that
    /// don't fit go to the overflow chest when one was provided; otherwise they're moved to
    /// the target location so they aren't stranded where the player stands.
    /// </summary>
    private void CollectNewDebris(
        GameLocation? playerLocation,
        GameLocation targetLocation,
        int playerStart,
        int targetStart,
        Chest? chest,
        AutomationResult result)
    {
        if (playerLocation == null)
        {
            this.CollectRange(targetLocation, targetStart, chest, result, null);
            return;
        }

        if (ReferenceEquals(playerLocation, targetLocation))
        {
            this.CollectRange(targetLocation, targetStart, chest, result, null);
            return;
        }

        this.CollectRange(playerLocation, playerStart, chest, result, targetLocation);
        this.CollectRange(targetLocation, targetStart, chest, result, null);
    }

    private void CollectRange(
        GameLocation source,
        int start,
        Chest? chest,
        AutomationResult result,
        GameLocation? moveTo)
    {
        for (int i = source.debris.Count - 1; i >= start && i >= 0; i--)
        {
            if (i >= source.debris.Count)
                continue;

            Debris debris = source.debris[i];
            Item? item = debris.item;
            if (item == null)
                continue;

            if (Game1.player.addItemToInventoryBool(item))
            {
                source.debris.RemoveAt(i);
                result.CollectedDrops++;
                continue;
            }

            if (chest != null)
            {
                Item? leftover = chest.addItem(item);
                if (leftover == null)
                {
                    // Inventory full: surplus item stored in the nearby chest.
                    source.debris.RemoveAt(i);
                    result.ChestItems++;
                    continue;
                }

                // The chest is (partially) full: the remainder falls back to the field.
                result.ChestFullFallbacks++;
                debris.item = leftover;
            }

            if (moveTo != null)
            {
                source.debris.RemoveAt(i);
                moveTo.debris.Add(debris);
            }
        }
    }

    /// <summary>Find the nearest chest within the configured radius of a tile.</summary>
    private Chest? FindNearestChest(GameLocation location, Vector2 tile)
    {
        Chest? best = null;
        float bestDistance = float.MaxValue;

        foreach (KeyValuePair<Vector2, SObject> pair in location.objects.Pairs)
        {
            if (pair.Value is not Chest chest)
                continue;

            float distance = (chest.TileLocation - tile).Length() * 64f;
            if (distance <= this.config.ChestSearchRadius && distance < bestDistance)
            {
                best = chest;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Plant one seed into empty tilled soil.</summary>
    private void TryPlant(
        GameLocation location,
        SoilTarget soil,
        List<SeedCandidate> seeds,
        AutomationResult result)
    {
        foreach (SeedCandidate candidate in seeds)
        {
            int slot = candidate.Slot;
            if (slot < 0 || slot >= Game1.player.Items.Count)
                continue;

            Item? item = Game1.player.Items[slot];
            if (item == null || item.Stack <= 0 || !ReferenceEquals(item, candidate.Item))
                continue;

            string resolved = Crop.ResolveSeedId(item.ItemId, location);
            if (!Crop.TryGetData(resolved, out CropData data)
                || data.Seasons == null
                || data.Seasons.Count == 0)
            {
                continue;
            }

            bool isGardenPot = soil.IsGardenPot;
            bool defaultAllowed = isGardenPot
                ? !location.IsOutdoors
                : location.GetData()?.CanPlantHere ?? location.IsFarm;

            if (!location.CheckItemPlantRules(resolved, isGardenPot, defaultAllowed, out _))
                continue;

            bool seasonMatters = !isGardenPot || location.IsOutdoors;
            if (seasonMatters
                && !location.SeedsIgnoreSeasonsHere()
                && !data.Seasons.Contains(location.GetSeason()))
            {
                continue;
            }

            // Don't plant raised seeds (trellis crops) under the player.
            if (data.IsRaised
                && Game1.player.currentLocation == location
                && Utility.doesRectangleIntersectTile(
                    Game1.player.GetBoundingBox(),
                    (int)soil.Tile.X,
                    (int)soil.Tile.Y))
            {
                continue;
            }

            if (!this.TakeAction())
                return;

            try
            {
                soil.Dirt.crop = new Crop(resolved, (int)soil.Tile.X, (int)soil.Tile.Y, location);
                soil.Dirt.applySpeedIncreases(Game1.player);
                Game1.stats.SeedsSown++;
                soil.Dirt.nearWaterForPaddy.Value = -1;

                if (soil.Dirt.hasPaddyCrop() && soil.Dirt.paddyWaterCheck())
                {
                    soil.Dirt.state.Value = HoeDirt.watered;
                    soil.Dirt.updateNeighbors();
                }

                soil.Dirt.updateNeighbors();

                item.Stack--;
                if (item.Stack <= 0)
                    Game1.player.Items[slot] = null;

                result.Planted++;
            }
            catch (Exception ex)
            {
                this.mod.Log(
                    $"Planting failed at ({soil.Tile.X},{soil.Tile.Y}): {ex.Message}",
                    LogLevel.Warn
                );
            }

            return;
        }
    }

    /// <summary>Collect the seed stacks in the player's inventory that may be used.</summary>
    private List<SeedCandidate> BuildSeedCandidates()
    {
        List<SeedCandidate> candidates = new List<SeedCandidate>();
        string preferred = this.config.PreferredSeedItemId.Trim();

        for (int i = 0; i < Game1.player.Items.Count; i++)
        {
            Item? item = Game1.player.Items[i];
            if (item == null || item.Stack <= 0 || item.Category != SObject.SeedsCategory)
                continue;

            if (preferred.Length > 0 && !this.MatchesItemId(item, preferred))
                continue;

            candidates.Add(new SeedCandidate(i, item));
        }

        return candidates;
    }

    private bool MatchesItemId(Item item, string id)
    {
        return string.Equals(item.ItemId, id, StringComparison.OrdinalIgnoreCase)
            || string.Equals(item.QualifiedItemId, id, StringComparison.OrdinalIgnoreCase)
            || string.Equals(item.QualifiedItemId, "(O)" + id, StringComparison.OrdinalIgnoreCase);
    }

    private bool TakeAction()
    {
        if (this.IsActionLimitReached())
            return false;

        this.actionsThisPass++;
        return true;
    }

    private bool IsActionLimitReached()
    {
        return this.config.MaxActionsPerPass > 0
            && this.actionsThisPass >= this.config.MaxActionsPerPass;
    }

    /// <summary>A tilled soil tile: regular dirt or the dirt inside a garden pot.</summary>
    private sealed class SoilTarget
    {
        public Vector2 Tile;
        public HoeDirt Dirt;
        public IndoorPot? Pot;

        public SoilTarget(Vector2 tile, HoeDirt dirt, IndoorPot? pot)
        {
            this.Tile = tile;
            this.Dirt = dirt;
            this.Pot = pot;
        }

        public bool IsGardenPot => this.Pot != null;
    }

    /// <summary>A seed stack in the player's inventory, with its slot index.</summary>
    private sealed class SeedCandidate
    {
        public int Slot;
        public Item Item;

        public SeedCandidate(int slot, Item item)
        {
            this.Slot = slot;
            this.Item = item;
        }
    }
}
