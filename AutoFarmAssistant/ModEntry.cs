using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace AutoFarmAssistant;

/// <summary>Entry point and loop controller for the mod.</summary>
public sealed class ModEntry : Mod
{
    private FarmAutomation automation = null!;
    private AutoFisher fisher = null!;
    private bool running;
    private bool announceNextPass;
    private bool warnedInventoryFull;
    private int nextRunTick;
    private AutoFarmSettingsMenu? settingsMenu;

    // scheduled (in-game time) trigger state
    private uint scheduleDay;
    private bool scheduleObservedBefore;
    private bool scheduleFiredToday;

    // top-left giant crop notice state
    private bool giantNoticeVisible;
    private uint giantNoticeDay;
    private uint giantNoticeDismissedDay = uint.MaxValue;
    private int giantNoticeCount;
    private Microsoft.Xna.Framework.Rectangle giantNoticeRect;

    internal ModConfig Config { get; private set; } = new();

    public override void Entry(IModHelper helper)
    {
        this.Config = this.LoadConfig(helper);
        this.automation = new FarmAutomation(this, this.Config);
        this.fisher = new AutoFisher(this);

        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;

        this.RegisterGenericModConfigMenu();

        this.Monitor.Log(
            $"{this.ModManifest.Name} {this.ModManifest.Version} loaded. Press F8 to start, F9 to stop (configurable).",
            LogLevel.Info
        );
    }

    /// <summary>Translate a key, falling back to the key itself if translation fails.</summary>
    internal string T(string key, object? tokens = null)
    {
        try
        {
            return (
                tokens == null
                    ? this.Helper.Translation.Get(key)
                    : this.Helper.Translation.Get(key, tokens)
            ).ToString();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Translation error for '{key}': {ex.Message}", LogLevel.Warn);
            return key;
        }
    }

    /// <summary>Write to the SMAPI log.</summary>
    internal void Log(string message, LogLevel level = LogLevel.Trace)
    {
        this.Monitor.Log(message, level);
    }

    /// <summary>Show a HUD message if enabled in the config.</summary>
    internal void Hud(string text, bool error = false)
    {
        if (!this.Config.ShowHudMessages)
            return;

        Game1.addHUDMessage(
            error ? new HUDMessage(text, HUDMessage.error_type) : new HUDMessage(text, 5000f)
        );
    }

    /// <summary>Whether the automation is allowed to act right now.</summary>
    internal static bool CanRunNow()
    {
        return Context.IsWorldReady
            && Context.IsMainPlayer
            && Context.IsPlayerFree
            && !Game1.paused
            && !Game1.eventUp
            && Game1.currentLocation != null
            && Game1.player != null
            && Game1.player.canMove
            && !Game1.player.UsingTool;
    }

    private int IntervalTicks
    {
        get
        {
            int ticks = (int)Math.Round(this.Config.IntervalMilliseconds / 1000.0 * 60.0);
            return Math.Max(6, ticks);
        }
    }

    private ModConfig LoadConfig(IModHelper helper)
    {
        ModConfig config;
        try
        {
            config = helper.ReadConfig<ModConfig>();
        }
        catch (Exception ex)
        {
            this.Monitor.Log(
                $"Could not read config.json, using defaults. Error: {ex.Message}",
                LogLevel.Warn
            );
            config = new ModConfig();
        }

        ApplyConfigConstraints(config);
        return config;
    }

    /// <summary>Clamp and normalize config values so the automation never misbehaves.</summary>
    internal static void ApplyConfigConstraints(ModConfig config)
    {
        config.IntervalMilliseconds = Math.Clamp(config.IntervalMilliseconds, 100, 10000);
        config.MaxActionsPerPass = Math.Clamp(config.MaxActionsPerPass, 0, 5000);
        if (config.ScheduleTime < 600)
            config.ScheduleTime = 600;
        if (config.ScheduleTime > 2550)
            config.ScheduleTime = 2550;
        config.ScheduleTime = config.ScheduleTime / 10 * 10;
        if (config.ExtraLocationNames == null)
            config.ExtraLocationNames = Array.Empty<string>();
        if (config.PreferredSeedItemId == null)
            config.PreferredSeedItemId = "";
        if (config.StartKeybind == null)
            config.StartKeybind = new KeybindList(SButton.F8);
        if (config.StopKeybind == null)
            config.StopKeybind = new KeybindList(SButton.F9);
        if (config.SettingsKeybind == null)
            config.SettingsKeybind = new KeybindList(SButton.F10);
        if (config.FishingKeybind == null)
            config.FishingKeybind = new KeybindList(SButton.F7);
        if (config.ChestSearchRadius < 64)
            config.ChestSearchRadius = 64;
        if (config.ChestSearchRadius > 2048)
            config.ChestSearchRadius = 2048;
    }

    /// <summary>Validate the current config and write it to config.json.</summary>
    internal void SaveConfig()
    {
        ApplyConfigConstraints(this.Config);
        this.Helper.WriteConfig(this.Config);
    }

    internal static string FormatGameTime(int time)
    {
        return $"{time / 100:00}:{time % 100:00}";
    }

    /// <summary>Whether the given keybinding (including modifier combos) was just pressed.</summary>
    private bool MatchesPress(KeybindList bindings, SButton button)
    {
        foreach (Keybind keybind in bindings.Keybinds)
        {
            if (keybind.Buttons.Length == 0)
                continue;

            bool contains = false;
            foreach (SButton candidate in keybind.Buttons)
            {
                if (candidate == button)
                {
                    contains = true;
                    break;
                }
            }
            if (!contains)
                continue;

            bool allDown = true;
            foreach (SButton candidate in keybind.Buttons)
            {
                if (!this.Helper.Input.IsDown(candidate))
                {
                    allDown = false;
                    break;
                }
            }
            if (allDown)
                return true;
        }
        return false;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        // ---- interactions while the built-in settings page is open ----
        if (this.settingsMenu?.IsOpen == true)
        {
            // key capture for keybind rows
            if (this.settingsMenu.IsCapturing)
            {
                if (e.Button == SButton.Escape)
                {
                    this.settingsMenu.CancelCapture();
                    this.Helper.Input.Suppress(e.Button);
                }
                else if (IsBindableButton(e.Button))
                {
                    this.settingsMenu.CompleteCapture(e.Button);
                    this.Helper.Input.Suppress(e.Button);
                }
                return;
            }

            // Escape while editing a text row commits the text instead of closing the menu
            if (this.settingsMenu.IsEditingText && e.Button == SButton.Escape)
            {
                this.settingsMenu.CommitEdit();
                this.Helper.Input.Suppress(e.Button);
                return;
            }

            return; // menu is open: ignore loop keys and banner clicks
        }

        // Click-to-dismiss on the giant crop banner.
        this.TryDismissGiantNotice(e);

        // Built-in settings page hotkey.
        if (this.MatchesPress(this.Config.SettingsKeybind, e.Button))
        {
            if (Game1.activeClickableMenu == null && Game1.chatBox?.isActive() != true)
            {
                this.Helper.Input.Suppress(e.Button);
                this.OpenSettingsMenu();
            }
            return;
        }

        // Auto fishing hotkey: arm after the rod is cast, or disarm when already armed.
        if (this.MatchesPress(this.Config.FishingKeybind, e.Button))
        {
            if (Game1.activeClickableMenu == null && Game1.chatBox?.isActive() != true)
            {
                this.Helper.Input.Suppress(e.Button);
                if (this.fisher.Armed)
                    this.fisher.Disarm();
                else
                    this.fisher.TryArm();
            }
            return;
        }

        // Start / stop keys.
        bool isStart = this.MatchesPress(this.Config.StartKeybind, e.Button);
        bool isStop = this.MatchesPress(this.Config.StopKeybind, e.Button);
        if (!isStart && !isStop)
            return;

        // Don't trigger while the player is typing in the chat box or another menu is open.
        if (Game1.chatBox?.isActive() == true || Game1.activeClickableMenu != null)
            return;

        this.Helper.Input.Suppress(e.Button);

        if (isStop)
        {
            this.StopAutomation();
            return;
        }

        this.StartAutomation();
    }

    /// <summary>Whether a pressed button is acceptable as a keybinding (no mouse, no Escape).</summary>
    private static bool IsBindableButton(SButton button)
    {
        return button != SButton.Escape
            && button != SButton.MouseLeft
            && button != SButton.MouseRight
            && button != SButton.MouseMiddle
            && button != SButton.MouseX1
            && button != SButton.MouseX2;
    }

    private void OpenSettingsMenu()
    {
        if (Game1.activeClickableMenu != null)
            return;

        this.settingsMenu = new AutoFarmSettingsMenu(this);
        Game1.activeClickableMenu = this.settingsMenu;
        Game1.playSound("bigSelect");
        this.Monitor.Log("Opened the built-in settings page.", LogLevel.Trace);
    }

    private void StartAutomation()
    {
        if (this.running)
        {
            // Already running: ignore repeated presses (e.g. keyboard auto-repeat) quietly.
            this.Monitor.Log("Auto farm is already running.", LogLevel.Trace);
            return;
        }

        if (!Context.IsMainPlayer)
        {
            this.Hud(this.T("host-only"), error: true);
            this.Monitor.Log("Only the main player can start automation in multiplayer.", LogLevel.Warn);
            return;
        }

        this.running = true;
        this.announceNextPass = true;
        this.warnedInventoryFull = false;
        this.nextRunTick = Game1.ticks;

        this.Monitor.Log("Auto farm started.", LogLevel.Info);

        if (!CanRunNow())
        {
            this.Hud(this.T("started-waiting"));
            return;
        }

        this.RunOnePass(announce: true);
        this.announceNextPass = false;
    }

    private void StopAutomation()
    {
        bool wasRunning = this.running;
        this.running = false;
        this.announceNextPass = false;
        this.warnedInventoryFull = false;

        if (wasRunning)
        {
            this.Hud(this.T("stopped"));
            this.Monitor.Log("Auto farm stopped.", LogLevel.Info);
        }
        else
        {
            this.Hud(this.T("not-running"));
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
        {
            this.running = false;
            this.fisher.ForceDisarm(silent: true);
            return;
        }

        if (!Context.IsMainPlayer)
        {
            this.running = false;
            return;
        }

        // Auto fishing runs independently of the farming loop.
        this.fisher.Update();

        // Scheduled start based on the in-game clock.
        this.TryScheduledStart();

        if (!this.running)
            return;

        if (!CanRunNow())
            return;

        if (Game1.ticks < this.nextRunTick)
            return;

        this.RunOnePass(announce: this.announceNextPass);
        this.announceNextPass = false;
    }

    /// <summary>Start the loop once per day when the in-game clock reaches the configured time.</summary>
    private void TryScheduledStart()
    {
        if (!this.Config.ScheduleEnabled || this.running)
            return;

        uint day = Game1.stats.DaysPlayed;
        if (day != this.scheduleDay)
        {
            this.scheduleDay = day;
            this.scheduleObservedBefore = false;
            this.scheduleFiredToday = false;
        }

        int now = Game1.timeOfDay;
        int target = this.Config.ScheduleTime;

        if (now < target)
        {
            this.scheduleObservedBefore = true;
            return;
        }

        if (this.scheduleFiredToday || !this.scheduleObservedBefore)
            return;

        this.scheduleFiredToday = true;
        this.Monitor.Log(
            $"Scheduled start: in-game time {FormatGameTime(now)} reached {FormatGameTime(target)}.",
            LogLevel.Info
        );
        this.Hud(this.T("scheduled-start", new { time = FormatGameTime(target) }));
        this.StartAutomation();
    }

    private void RunOnePass(bool announce)
    {
        AutomationResult result;
        try
        {
            result = this.automation.RunPass();
        }
        catch (Exception ex)
        {
            this.running = false;
            this.Monitor.Log($"Automation stopped after an unexpected error: {ex}", LogLevel.Error);
            this.Hud(this.T("error"), error: true);
            return;
        }

        this.nextRunTick = Game1.ticks + this.IntervalTicks;

        if (announce)
        {
            this.Hud(
                this.T(
                    "started",
                    new
                    {
                        soils = result.Soils,
                        giants = result.GiantCrops,
                        protectedTiles = result.ProtectedTiles,
                        harvested = result.Harvested,
                        watered = result.Watered,
                        planted = result.Planted,
                        picked = result.CollectedDrops,
                        errors = result.Errors,
                    }
                )
            );
            this.Monitor.Log(
                $"Auto farm pass: {result.Soils} soil tiles, {result.GiantCrops} giant crops "
                    + $"({result.ProtectedTiles} protected tiles), {result.Harvested} harvested, "
                    + $"{result.Watered} watered, {result.Planted} planted, "
                    + $"{result.CollectedDrops} drops collected, {result.Errors} errors.",
                LogLevel.Info
            );
        }
        else if (this.Config.VerboseLogging)
        {
            this.Monitor.Log(
                $"Pass: harvest={result.Harvested}, water={result.Watered}, plant={result.Planted}, "
                    + $"dead={result.DeadCropsRemoved}, drops={result.CollectedDrops}, "
                    + $"giants={result.GiantCrops}, protected={result.ProtectedTiles}, errors={result.Errors}.",
                LogLevel.Debug
            );
        }

        // Giant crop reminder: shows for one in-game day, click to dismiss.
        this.UpdateGiantNotice(result.GiantCrops);

        // Surplus items went into a nearby chest instead of being paused.
        if (result.ChestItems > 0)
            this.Hud(this.T("chest-overflow", new { count = result.ChestItems }));

        // The chest was full too: the remainder was left on the field.
        if (result.ChestFullFallbacks > 0)
            this.Hud(this.T("chest-full"), error: true);

        if (result.InventoryFullSkips > 0)
        {
            if (!this.warnedInventoryFull)
            {
                this.Hud(this.T("inventory-full"), error: true);
                this.warnedInventoryFull = true;
            }
        }
        else
        {
            this.warnedInventoryFull = false;
        }
    }

    // ---------------- top-left overlays ----------------

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        Microsoft.Xna.Framework.Vector2 pos = new(16f, 16f);

        if (this.running)
        {
            this.DrawBanner(
                e.SpriteBatch,
                ref pos,
                this.T("hud-loop-running"),
                new Microsoft.Xna.Framework.Color(24, 92, 122),
                Microsoft.Xna.Framework.Color.White,
                out _
            );
        }

        if (this.fisher.Armed)
        {
            this.DrawBanner(
                e.SpriteBatch,
                ref pos,
                this.T("fishing-hud"),
                new Microsoft.Xna.Framework.Color(10, 74, 96),
                new Microsoft.Xna.Framework.Color(216, 246, 255),
                out _
            );
        }

        if (this.giantNoticeVisible)
        {
            this.DrawBanner(
                e.SpriteBatch,
                ref pos,
                this.T("hud-giant-found", new { count = this.giantNoticeCount }),
                new Microsoft.Xna.Framework.Color(150, 94, 10),
                new Microsoft.Xna.Framework.Color(255, 246, 214),
                out Microsoft.Xna.Framework.Rectangle rect
            );
            this.giantNoticeRect = rect;
        }
    }

    private void DrawBanner(
        Microsoft.Xna.Framework.Graphics.SpriteBatch batch,
        ref Microsoft.Xna.Framework.Vector2 pos,
        string text,
        Microsoft.Xna.Framework.Color background,
        Microsoft.Xna.Framework.Color foreground,
        out Microsoft.Xna.Framework.Rectangle rect)
    {
        Microsoft.Xna.Framework.Graphics.SpriteFont font = Game1.smallFont;
        Microsoft.Xna.Framework.Vector2 size = font.MeasureString(text);
        rect = new Microsoft.Xna.Framework.Rectangle(
            (int)pos.X - 8,
            (int)pos.Y - 6,
            (int)size.X + 16,
            (int)size.Y + 12
        );

        batch.Draw(Game1.staminaRect, rect, background * 0.88f);
        batch.DrawString(font, text, pos + new Microsoft.Xna.Framework.Vector2(1f, 1f), Microsoft.Xna.Framework.Color.Black * 0.65f);
        batch.DrawString(font, text, pos, foreground);

        pos.Y += size.Y + 18f;
    }

    /// <summary>Update the giant crop reminder: one in-game day lifetime, click to dismiss.</summary>
    private void UpdateGiantNotice(int giantCropCount)
    {
        uint day = Game1.stats.DaysPlayed;

        // Expire after one in-game day.
        if (this.giantNoticeVisible && day != this.giantNoticeDay)
            this.giantNoticeVisible = false;

        if (giantCropCount <= 0)
            return;

        if (this.giantNoticeVisible)
        {
            this.giantNoticeCount = giantCropCount;
            return;
        }

        // Already dismissed today: don't re-show until the next in-game day.
        if (this.giantNoticeDismissedDay == day)
            return;

        this.giantNoticeVisible = true;
        this.giantNoticeDay = day;
        this.giantNoticeCount = giantCropCount;
    }

    private void TryDismissGiantNotice(ButtonPressedEventArgs e)
    {
        if (!this.giantNoticeVisible || e.Button != SButton.MouseLeft)
            return;

        Microsoft.Xna.Framework.Vector2 cursor = e.Cursor.ScreenPixels;
        if (this.giantNoticeRect.Contains((int)cursor.X, (int)cursor.Y))
        {
            this.Helper.Input.Suppress(e.Button);
            this.giantNoticeVisible = false;
            this.giantNoticeDismissedDay = Game1.stats.DaysPlayed;
            this.Monitor.Log("Giant crop notice dismissed by click.", LogLevel.Trace);
        }
    }

    // ---------------- Generic Mod Config Menu integration ----------------

    private void RegisterGenericModConfigMenu()
    {
        IGenericModConfigMenuApi? gmcm =
            this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
        {
            this.Monitor.Log(
                "Generic Mod Config Menu is not installed; edit config.json to change keys or schedule.",
                LogLevel.Debug
            );
            return;
        }

        try
        {
            gmcm.Register(
                this.ModManifest,
                reset: () => this.Config = new ModConfig(),
                save: () => this.SaveConfig(),
                titleScreenOnly: false
            );

            gmcm.AddSectionTitle(this.ModManifest, () => this.T("gmcm-section-keys"));
            this.AddKeybindOption(
                gmcm,
                () => this.Config.StartKeybind,
                value => this.Config.StartKeybind = value,
                this.T("gmcm-start-key")
            );
            this.AddKeybindOption(
                gmcm,
                () => this.Config.StopKeybind,
                value => this.Config.StopKeybind = value,
                this.T("gmcm-stop-key")
            );
            this.AddKeybindOption(
                gmcm,
                () => this.Config.SettingsKeybind,
                value => this.Config.SettingsKeybind = value,
                this.T("gmcm-settings-key")
            );
            this.AddKeybindOption(
                gmcm,
                () => this.Config.FishingKeybind,
                value => this.Config.FishingKeybind = value,
                this.T("gmcm-fishing-key")
            );

            gmcm.AddSectionTitle(this.ModManifest, () => this.T("gmcm-section-schedule"));
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.ScheduleEnabled,
                value => this.Config.ScheduleEnabled = value,
                () => this.T("gmcm-schedule-enabled"),
                () => this.T("gmcm-schedule-enabled-tip")
            );
            gmcm.AddNumberOption(
                this.ModManifest,
                () => this.Config.ScheduleTime,
                value => this.Config.ScheduleTime = value,
                () => this.T("gmcm-schedule-time"),
                () => this.T("gmcm-schedule-time-tip"),
                min: 600,
                max: 2550,
                interval: 10,
                formatValue: value => FormatGameTime(value)
            );

            gmcm.AddSectionTitle(this.ModManifest, () => this.T("gmcm-section-loop"));
            gmcm.AddNumberOption(
                this.ModManifest,
                () => this.Config.IntervalMilliseconds,
                value => this.Config.IntervalMilliseconds = value,
                () => this.T("gmcm-interval"),
                null,
                min: 100,
                max: 10000,
                interval: 50,
                formatValue: value => value + " ms"
            );
            gmcm.AddNumberOption(
                this.ModManifest,
                () => this.Config.MaxActionsPerPass,
                value => this.Config.MaxActionsPerPass = value,
                () => this.T("gmcm-max-actions"),
                null,
                min: 0,
                max: 5000,
                interval: 50,
                formatValue: value => value == 0 ? this.T("gmcm-unlimited") : value.ToString()
            );
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.HarvestCrops,
                value => this.Config.HarvestCrops = value,
                () => this.T("gmcm-harvest")
            );
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.WaterCrops,
                value => this.Config.WaterCrops = value,
                () => this.T("gmcm-water")
            );
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.PlantSeeds,
                value => this.Config.PlantSeeds = value,
                () => this.T("gmcm-plant")
            );
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.ReplaceDeadCrops,
                value => this.Config.ReplaceDeadCrops = value,
                () => this.T("gmcm-replace-dead")
            );
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.IncludeGardenPots,
                value => this.Config.IncludeGardenPots = value,
                () => this.T("gmcm-garden-pots")
            );
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.ChestOverflowEnabled,
                value => this.Config.ChestOverflowEnabled = value,
                () => this.T("gmcm-chest")
            );
            gmcm.AddNumberOption(
                this.ModManifest,
                () => this.Config.ChestSearchRadius,
                value => this.Config.ChestSearchRadius = value,
                () => this.T("gmcm-chest-radius"),
                null,
                min: 64,
                max: 2048,
                interval: 64,
                formatValue: value => value + " px"
            );
            gmcm.AddBoolOption(
                this.ModManifest,
                () => this.Config.ShowHudMessages,
                value => this.Config.ShowHudMessages = value,
                () => this.T("gmcm-hud")
            );
            gmcm.AddTextOption(
                this.ModManifest,
                () => this.Config.PreferredSeedItemId,
                value => this.Config.PreferredSeedItemId = value,
                () => this.T("gmcm-seed"),
                () => this.T("gmcm-seed-tip")
            );
            gmcm.AddTextOption(
                this.ModManifest,
                () => string.Join(",", this.Config.ExtraLocationNames),
                value => this.Config.ExtraLocationNames = ParseLocationNames(value),
                () => this.T("gmcm-locations"),
                () => this.T("gmcm-locations-tip")
            );

            this.Monitor.Log("Registered with Generic Mod Config Menu.", LogLevel.Debug);
        }
        catch (Exception ex)
        {
            this.Monitor.Log(
                $"Generic Mod Config Menu registration failed (its version may be too old): {ex.Message}",
                LogLevel.Warn
            );
        }
    }

    /// <summary>Add a keybind option compatible with both current and older GMCM versions.</summary>
    private void AddKeybindOption(
        IGenericModConfigMenuApi gmcm,
        Func<KeybindList> getValue,
        Action<KeybindList> setValue,
        string name)
    {
        try
        {
            gmcm.AddKeybindList(this.ModManifest, getValue, setValue, () => name);
            return;
        }
        catch (Exception)
        {
            // fall through to the older API below
        }

        try
        {
            gmcm.AddKeybind(this.ModManifest, getValue, setValue, () => name);
            return;
        }
        catch (Exception)
        {
            // fall through
        }

        this.Monitor.Log(
            "Could not add keybind options: Generic Mod Config Menu is too old. Edit config.json instead.",
            LogLevel.Warn
        );
    }

    internal static string[] ParseLocationNames(string value)
    {
        string[] parts = (value ?? "").Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
            parts[i] = parts[i].Trim();
        return parts;
    }

    // ---------------- save / day lifecycle ----------------

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        // A save was loaded. Always require a fresh start (key press or schedule) in the new session.
        if (this.settingsMenu?.IsOpen == true)
            this.settingsMenu.exitThisMenu(playSound: false);
        this.fisher.ForceDisarm(silent: true);

        this.running = false;
        this.announceNextPass = false;
        this.warnedInventoryFull = false;
        this.giantNoticeVisible = false;
        this.scheduleDay = Game1.stats.DaysPlayed;
        this.scheduleObservedBefore = Game1.timeOfDay < this.Config.ScheduleTime;
        this.scheduleFiredToday = false;
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.scheduleDay = Game1.stats.DaysPlayed;
        this.scheduleObservedBefore = false;
        this.scheduleFiredToday = false;
        this.warnedInventoryFull = false;
    }
}
