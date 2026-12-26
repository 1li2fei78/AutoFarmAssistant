using System;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Tools;

namespace AutoFarmAssistant;

/// <summary>
/// Auto fishing: arm with F7 after the rod is cast into water, auto-hooks when a fish nibbles,
/// autopilots the minigame bar, and disarms automatically when the player reels in (or when
/// the inventory is full).
/// </summary>
internal sealed class AutoFisher
{
    private readonly ModEntry mod;
    private BobberBar? lastBar;
    private bool chasingTreasure;

    /// <summary>Whether auto fishing is currently armed.</summary>
    public bool Armed { get; private set; }

    public AutoFisher(ModEntry mod)
    {
        this.mod = mod;
    }

    /// <summary>Try to arm auto fishing; requires the rod to be cast and waiting in water.</summary>
    public bool TryArm()
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return false;

        FishingRod? rod = Game1.player?.CurrentTool as FishingRod;
        if (rod == null || !rod.isFishing)
        {
            this.mod.Hud(this.mod.T("fishing-not-ready"));
            return false;
        }

        this.Armed = true;
        this.lastBar = null;
        this.chasingTreasure = false;
        this.mod.Hud(this.mod.T("fishing-armed"));
        this.mod.Log("Auto fishing armed.", LogLevel.Info);
        return true;
    }

    /// <summary>Disarm with the standard "stopped" message.</summary>
    public void Disarm()
    {
        this.Disarm("fishing-stopped");
    }

    /// <summary>Disarm with a specific HUD message key.</summary>
    public void Disarm(string messageKey)
    {
        if (!this.Armed)
            return;

        this.Armed = false;
        this.lastBar = null;
        this.chasingTreasure = false;
        this.mod.Hud(this.mod.T(messageKey));
        this.mod.Log("Auto fishing stopped.", LogLevel.Info);
        this.mod.Log($"Auto fishing stop reason: {messageKey}", LogLevel.Trace);
    }

    /// <summary>Disarm without any message (save load, returning to title, etc.).</summary>
    public void ForceDisarm(bool silent)
    {
        if (!this.Armed)
            return;

        this.Armed = false;
        this.lastBar = null;
        this.chasingTreasure = false;
        if (!silent)
            this.mod.Hud(this.mod.T("fishing-stopped"));
        this.mod.Log("Auto fishing stopped.", LogLevel.Info);
    }

    /// <summary>Per-tick update: stop conditions, auto-hook, and minigame autopilot.</summary>
    public void Update()
    {
        if (!this.Armed)
            return;

        if (!Context.IsWorldReady || !Context.IsMainPlayer || Game1.player == null)
        {
            this.ForceDisarm(silent: true);
            return;
        }

        // While the fishing minigame is open, drive the green bar first, before any rod or
        // inventory checks: a transient state during hooking must never leave the bar
        // unpiloted mid-minigame.
        if (Game1.activeClickableMenu is BobberBar bar)
        {
            this.DriveMinigame(bar);
            return;
        }

        this.lastBar = null;

        FishingRod? rod = Game1.player.CurrentTool as FishingRod;
        bool fishingActive = rod != null
            && (rod.isFishing || rod.isNibbling || rod.hit || rod.isReeling
                || rod.pullingOutOfWater || rod.castedButBobberStillInAir);
        if (!fishingActive)
        {
            this.Disarm();
            return;
        }

        // Stop when the inventory is full, as required.
        if (Game1.player.isInventoryFull())
        {
            this.Disarm("fishing-inventory-full");
            return;
        }

        // Auto-hook: same call the AutoHook enchantment uses (DoFunction with power 1).
        if (rod!.isNibbling && Game1.activeClickableMenu == null)
        {
            rod.DoFunction(
                Game1.player.currentLocation,
                (int)rod.bobber.X,
                (int)rod.bobber.Y,
                1,
                Game1.player
            );
        }
    }

    /// <summary>Keep the green bar centered on the fish, or on a visible treasure chest first.</summary>
    private void DriveMinigame(BobberBar bar)
    {
        if (!ReferenceEquals(this.lastBar, bar))
        {
            this.lastBar = bar;
            this.chasingTreasure = false;
            this.mod.Log("Auto fishing: piloting the minigame.", LogLevel.Trace);
        }

        // Only chase the treasure once it has actually appeared on screen; before that
        // treasurePosition is still 0 and would pin the bar to the top. Keep the catch
        // progress safe first, then go for the chest, and fall back to the fish if the
        // progress starts draining.
        bool treasureVisible = bar.treasure && !bar.treasureCaught
            && bar.treasureAppearTimer <= 0f && bar.treasureScale > 0f;
        if (!treasureVisible)
        {
            this.chasingTreasure = false;
        }
        else if (!this.chasingTreasure && bar.distanceFromCatching >= 0.6f)
        {
            this.chasingTreasure = true;
        }
        else if (this.chasingTreasure && bar.distanceFromCatching < 0.35f)
        {
            this.chasingTreasure = false;
        }

        float target = this.chasingTreasure ? bar.treasurePosition : bar.bobberPosition;

        // The game's in-bar test puts the center of the catch window at
        // barPos + height/2 - 30, so mirror that to centre the fish (or treasure).
        float height = bar.bobberBarHeight;
        float position = target - height / 2f + 30f;
        position = Math.Clamp(position, 0f, Math.Max(0f, 568f - height));

        // Override both position and speed so the game's gravity/input integration can't
        // pull the bar off target between ticks.
        bar.bobberBarSpeed = 0f;
        bar.bobberBarPos = position;
    }
}
