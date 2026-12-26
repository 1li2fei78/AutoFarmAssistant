using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace AutoFarmAssistant;

/// <summary>
/// The mod's built-in settings page: a simple in-game menu (no Generic Mod Config Menu needed).
/// Click rows to toggle/change values, click keybind rows to capture a new key, and use the
/// scroll wheel to scroll. Changes are saved to config.json immediately.
/// </summary>
internal sealed class AutoFarmSettingsMenu : IClickableMenu
{
    private const int RowHeight = 44;
    private const int RowGap = 6;
    private const int RowStep = RowHeight + RowGap;

    private readonly ModEntry mod;
    private int scrollOffset;
    private int maxScroll;
    private int captureRow = -1;   // row index currently waiting for a new key
    private int editTextRow = -1;  // row index with an active text box
    private TextBox? editBox;

    /// <summary>The game tick on which a capture was handled, so the same key doesn't also close the menu.</summary>
    internal int CaptureHandledTick { get; private set; }

    private static readonly string[] Labels =
    {
        "settings-key-start",        // 0
        "settings-key-stop",         // 1
        "settings-key-settings",     // 2
        "settings-schedule",         // 3
        "settings-schedule-time",    // 4
        "settings-interval",         // 5
        "settings-max-actions",      // 6
        "settings-harvest",          // 7
        "settings-water",            // 8
        "settings-plant",            // 9
        "settings-replace-dead",     // 10
        "settings-garden-pots",      // 11
        "settings-hud",              // 12
        "settings-seed",             // 13
        "settings-locations",        // 14
        "settings-chest",            // 15
        "settings-chest-radius",     // 16
        "settings-fishing-key",      // 17
    };

    internal bool IsOpen => Game1.activeClickableMenu == this;

    internal bool IsCapturing => this.captureRow >= 0;

    internal bool IsEditingText => this.editBox != null;

    private bool layoutLogged;
    private bool drawErrorLogged;

    public AutoFarmSettingsMenu(ModEntry mod)
    {
        this.mod = mod;

        // Real layout is computed from the current viewport in UpdateLayout() every frame,
        // so the menu can never end up off-screen after a window resize or UI scale change.
        base.initialize(0, 0, 100, 100, showUpperRightCloseButton: true);
        this.UpdateLayout();
    }

    // ---------------- lifecycle ----------------

    /// <summary>
    /// Recompute the panel position and size from the current UI viewport, clamped so the
    /// panel always stays fully inside the screen. Only the viewport SIZE is used: its X/Y
    /// carry the world camera position in 1.6 and must not be used for UI layout.
    /// </summary>
    private void UpdateLayout()
    {
        int vw = Math.Max(320, Game1.uiViewport.Width);
        int vh = Math.Max(240, Game1.uiViewport.Height);

        this.width = Math.Min(760, vw - 24);
        this.height = Math.Min(620, vh - 100);
        this.xPositionOnScreen = (vw - this.width) / 2;
        this.yPositionOnScreen = (vh - this.height) / 2;

        // keep the X button glued to the panel's top-right corner
        if (this.upperRightCloseButton != null)
        {
            this.upperRightCloseButton.bounds.X = this.xPositionOnScreen + this.width - 44;
            this.upperRightCloseButton.bounds.Y = this.yPositionOnScreen - 8;
        }

        if (!this.layoutLogged)
        {
            this.layoutLogged = true;
            this.mod.Log(
                $"SettingsMenu layout: uiViewportSize={Game1.uiViewport.Width}x{Game1.uiViewport.Height} "
                + $"panel=({this.xPositionOnScreen},{this.yPositionOnScreen},{this.width}x{this.height})",
                LogLevel.Trace
            );
        }
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.UpdateLayout();
    }

    protected override void cleanupBeforeExit()
    {
        this.CommitEdit();
        base.cleanupBeforeExit();
    }

    public override void update(GameTime time)
    {
        base.update(time);
        this.UpdateLayout();

        // Keep the text box focused while typing (TextBox.Update would drop focus when the
        // cursor leaves its bounds, which makes typing very fragile).
        if (this.editBox != null)
            this.editBox.SelectMe();

        this.UpdateMaxScroll();
    }

    public override void draw(SpriteBatch b)
    {
        this.UpdateLayout();

        try
        {
            // dim the world behind the menu
            b.Draw(
                Game1.fadeToBlackRect,
                new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height),
                Color.Black * 0.6f
            );

            // solid panel fill first, then the textured box on top of it
            b.Draw(
                Game1.staminaRect,
                new Rectangle(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height),
                Color.White * 0.98f
            );
            IClickableMenu.drawTextureBox(
                b,
                this.xPositionOnScreen,
                this.yPositionOnScreen,
                this.width,
                this.height,
                Color.White
            );

        // title
        string title = this.mod.T("settings-title");
        Vector2 titleSize = Game1.dialogueFont.MeasureString(title);
        Utility.drawTextWithShadow(
            b,
            title,
            Game1.dialogueFont,
            new Vector2(this.xPositionOnScreen + (this.width - titleSize.X) / 2f, this.yPositionOnScreen + 16),
            Game1.textColor
        );

        // hint line
        string hint = this.captureRow >= 0
            ? this.mod.T("settings-capture-hint")
            : (this.editTextRow >= 0 ? this.mod.T("settings-text-hint") : this.mod.T("settings-scroll-hint"));
        Vector2 hintSize = Game1.smallFont.MeasureString(hint);
        Utility.drawTextWithShadow(
            b,
            hint,
            Game1.smallFont,
            new Vector2(this.xPositionOnScreen + (this.width - hintSize.X) / 2f, this.yPositionOnScreen + 52),
            Color.Gray
        );

        // rows
        Rectangle area = this.RowArea();
        for (int i = 0; i < Labels.Length; i++)
        {
            Rectangle row = this.RowRect(i, area);
            if (row.Bottom <= area.Top || row.Top >= area.Bottom)
                continue;

            bool hover = row.Contains(Game1.getMouseX(), Game1.getMouseY());
            IClickableMenu.drawTextureBox(b, row.X, row.Y, row.Width, row.Height, Color.White);
            b.Draw(
                Game1.staminaRect,
                row,
                (hover ? new Color(110, 165, 185) : Color.Black) * (hover ? 0.35f : 0.15f)
            );

            float textY = row.Y + (RowHeight - Game1.smallFont.LineSpacing) / 2f;
            Utility.drawTextWithShadow(
                b,
                this.mod.T(Labels[i]),
                Game1.smallFont,
                new Vector2(row.X + 14, textY),
                Game1.textColor
            );

            string value = this.RowValue(i);
            Color valueColor = this.captureRow == i
                ? Color.Gold
                : (this.editTextRow == i ? Color.DarkOrange : Game1.textColor);
            Vector2 valueSize = Game1.smallFont.MeasureString(value);
            Utility.drawTextWithShadow(
                b,
                value,
                Game1.smallFont,
                new Vector2(row.Right - 14 - valueSize.X, textY),
                valueColor
            );
        }

        this.editBox?.Draw(b);

        // close button
        base.draw(b);

        // The game draws the mouse cursor before menus; our full-screen dim overlay would
        // cover it, so draw the cursor again on top of everything.
        if (!Game1.options.hardwareCursor)
        {
            b.Draw(
                Game1.mouseCursors,
                new Vector2(Game1.getMouseX(), Game1.getMouseY()),
                Game1.getSourceRectForStandardTileSheet(Game1.mouseCursors, Game1.mouseCursor, 16, 16),
                Color.White,
                0f,
                Vector2.Zero,
                4f + Game1.dialogueButtonScale / 150f,
                SpriteEffects.None,
                1f
            );
        }
        }
        catch (Exception ex)
        {
            if (!this.drawErrorLogged)
            {
                this.drawErrorLogged = true;
                this.mod.Log($"SettingsMenu draw error: {ex}", LogLevel.Error);
            }
        }
    }

    // ---------------- input ----------------

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        base.receiveLeftClick(x, y, playSound);
        if (!this.IsOpen)
            return; // closed via the X button

        Rectangle area = this.RowArea();

        // Clicked outside an active text box: commit it.
        if (this.editBox != null)
        {
            Rectangle box = new Rectangle(
                this.editBox.X - 10,
                this.editBox.Y - 10,
                this.editBox.Width + 20,
                this.editBox.Height + 20
            );
            if (!box.Contains(x, y))
            {
                this.CommitEdit();
            }
            else
            {
                return; // click inside the box: keep typing
            }
        }

        for (int i = 0; i < Labels.Length; i++)
        {
            Rectangle row = this.RowRect(i, area);
            if (row.Bottom <= area.Top || row.Top >= area.Bottom)
                continue;
            if (!row.Contains(x, y))
                continue;

            this.HandleRowClick(i, row);
            break;
        }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true)
    {
        if (!this.IsOpen)
            return;

        // Right-click outside an active text box commits it, like a left-click does.
        if (this.editBox != null)
        {
            Rectangle box = new Rectangle(
                this.editBox.X - 10,
                this.editBox.Y - 10,
                this.editBox.Width + 20,
                this.editBox.Height + 20
            );
            if (!box.Contains(x, y))
                this.CommitEdit();
            else
                return;
        }

        int index = this.HitTestRow(x, y);
        if (IsNumberRow(index))
            this.AdjustNumber(index, -1); // right-click decreases the value
    }

    public override void receiveScrollWheelAction(int direction)
    {
        if (this.editBox != null)
            this.CommitEdit();

        this.scrollOffset = Math.Clamp(this.scrollOffset + direction * RowStep, 0, this.maxScroll);
    }

    public override void receiveKeyPress(Keys key)
    {
        // The key that just finished a capture (e.g. Escape) shouldn't also close the menu.
        if (Game1.ticks == this.CaptureHandledTick)
            return;

        if (this.captureRow >= 0)
        {
            if (key == Keys.Escape)
                this.CancelCapture();
            return; // the actual binding is captured through SMAPI's ButtonPressed event
        }

        if (this.editBox != null)
            return; // typing: don't let Escape close the menu (SMAPI commits the edit instead)

        // Arrow keys adjust the number row under the mouse cursor: ←/↓ decrease, →/↑ increase.
        if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down)
        {
            int index = this.HitTestRow(Game1.getMouseX(), Game1.getMouseY());
            if (IsNumberRow(index))
            {
                int direction = (key == Keys.Left || key == Keys.Down) ? -1 : 1;
                this.AdjustNumber(index, direction);
            }
            return;
        }

        base.receiveKeyPress(key);
    }

    // ---------------- row logic ----------------

    private Rectangle RowArea()
    {
        int top = this.yPositionOnScreen + 80;
        return new Rectangle(
            this.xPositionOnScreen + 24,
            top,
            this.width - 48,
            this.yPositionOnScreen + this.height - top - 16
        );
    }

    private Rectangle RowRect(int index, Rectangle area)
    {
        return new Rectangle(area.X, area.Y + index * RowStep - this.scrollOffset, area.Width, RowHeight);
    }

    private void UpdateMaxScroll()
    {
        Rectangle area = this.RowArea();
        this.maxScroll = Math.Max(0, Labels.Length * RowStep - area.Height);
        this.scrollOffset = Math.Clamp(this.scrollOffset, 0, this.maxScroll);
    }

    private void HandleRowClick(int index, Rectangle row)
    {
        // keybind rows: capture the next key press
        if (IsKeybindRow(index))
        {
            this.CommitEdit();
            this.captureRow = index;
            Game1.playSound("smallSelect");
            return;
        }

        // schedule toggle
        if (index == 3)
        {
            this.mod.Config.ScheduleEnabled = !this.mod.Config.ScheduleEnabled;
            this.mod.SaveConfig();
            Game1.playSound("coin");
            return;
        }

        // number rows: left-click increases by one step (right-click decreases, arrow keys too)
        if (IsNumberRow(index))
        {
            this.AdjustNumber(index, 1);
            return;
        }

        // boolean rows
        if (IsBoolRow(index))
        {
            this.ToggleBool(index);
            this.mod.SaveConfig();
            Game1.playSound("coin");
            return;
        }

        // text rows
        if (index == 13 || index == 14)
            this.StartTextEdit(index, row);
    }

    /// <summary>Hit-test the visible rows; returns the row index or -1 when none matches.</summary>
    private int HitTestRow(int x, int y)
    {
        Rectangle area = this.RowArea();
        for (int i = 0; i < Labels.Length; i++)
        {
            Rectangle row = this.RowRect(i, area);
            if (row.Bottom <= area.Top || row.Top >= area.Bottom)
                continue;
            if (row.Contains(x, y))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Adjust a number row by one step: direction +1 increases, -1 decreases.
    /// Holding LeftShift multiplies the step by 5 for coarse adjustment.
    /// Rows: 4 = schedule time (±10 min), 5 = interval (±50 ms), 6 = action cap (±50),
    /// 16 = chest search radius (±64 px).
    /// </summary>
    private void AdjustNumber(int index, int direction)
    {
        (int step, int min, int max) = this.NumberSpec(index);
        int factor = Keyboard.GetState().IsKeyDown(Keys.LeftShift) ? 5 : 1;
        int value = Math.Clamp(this.GetNumberValue(index) + direction * step * factor, min, max);
        if (index == 4)
            value = value / 10 * 10;

        this.SetNumberValue(index, value);
        this.mod.SaveConfig();
        Game1.playSound("smallSelect");
    }

    private static bool IsKeybindRow(int index) => index <= 2 || index == 17;

    private static bool IsNumberRow(int index) => index == 4 || index == 5 || index == 6 || index == 16;

    private static bool IsBoolRow(int index) => index == 3 || (index >= 7 && index <= 12) || index == 15;

    private int GetNumberValue(int index)
    {
        switch (index)
        {
            case 4: return this.mod.Config.ScheduleTime;
            case 5: return this.mod.Config.IntervalMilliseconds;
            case 16: return this.mod.Config.ChestSearchRadius;
            default: return this.mod.Config.MaxActionsPerPass;
        }
    }

    private void SetNumberValue(int index, int value)
    {
        switch (index)
        {
            case 4: this.mod.Config.ScheduleTime = value; break;
            case 5: this.mod.Config.IntervalMilliseconds = value; break;
            case 16: this.mod.Config.ChestSearchRadius = value; break;
            default: this.mod.Config.MaxActionsPerPass = value; break;
        }
    }

    private (int step, int min, int max) NumberSpec(int index)
    {
        switch (index)
        {
            case 4: return (10, 600, 2550);
            case 5: return (50, 100, 10000);
            case 16: return (64, 64, 2048);
            default: return (50, 0, 5000);
        }
    }

    private void ToggleBool(int index)
    {
        ModConfig config = this.mod.Config;
        switch (index)
        {
            case 7: config.HarvestCrops = !config.HarvestCrops; break;
            case 8: config.WaterCrops = !config.WaterCrops; break;
            case 9: config.PlantSeeds = !config.PlantSeeds; break;
            case 10: config.ReplaceDeadCrops = !config.ReplaceDeadCrops; break;
            case 11: config.IncludeGardenPots = !config.IncludeGardenPots; break;
            case 15: config.ChestOverflowEnabled = !config.ChestOverflowEnabled; break;
            default: config.ShowHudMessages = !config.ShowHudMessages; break;
        }
    }

    private void StartTextEdit(int index, Rectangle row)
    {
        this.CommitEdit();
        this.editTextRow = index;

        this.editBox = new TextBox(
            Game1.content.Load<Texture2D>("LooseSprites\\textBox"),
            null,
            Game1.smallFont,
            Game1.textColor
        )
        {
            X = row.Right - 280,
            Y = row.Y + 6,
            Width = 266,
            Text = this.RawTextValue(index),
        };
        this.editBox.SelectMe();
        Game1.playSound("smallSelect");
    }

    /// <summary>Apply the active text box to the config and close it.</summary>
    internal void CommitEdit()
    {
        if (this.editBox == null)
        {
            this.editTextRow = -1;
            return;
        }

        string text = this.editBox.Text.Trim();
        if (this.editTextRow == 13)
            this.mod.Config.PreferredSeedItemId = text;
        else if (this.editTextRow == 14)
            this.mod.Config.ExtraLocationNames = ModEntry.ParseLocationNames(text);

        this.editBox = null;
        this.editTextRow = -1;
        this.mod.SaveConfig();
    }

    /// <summary>Apply a captured key to the row waiting for it.</summary>
    internal void CompleteCapture(SButton button)
    {
        if (this.captureRow < 0)
            return;

        // Reject keys already used by another function of this mod (user input validation).
        if (this.ConflictsWithOtherBinding(button, this.captureRow))
        {
            this.mod.Hud(this.mod.T("settings-key-conflict"), error: true);
            Game1.playSound("cancel");
            return; // keep waiting for another key
        }

        KeybindList bind = new(button);
        switch (this.captureRow)
        {
            case 0: this.mod.Config.StartKeybind = bind; break;
            case 1: this.mod.Config.StopKeybind = bind; break;
            case 17: this.mod.Config.FishingKeybind = bind; break;
            default: this.mod.Config.SettingsKeybind = bind; break;
        }

        this.captureRow = -1;
        this.CaptureHandledTick = Game1.ticks;
        this.mod.SaveConfig();
        Game1.playSound("smallSelect");
    }

    /// <summary>Whether the button is already used as a single-key binding of another function.</summary>
    private bool ConflictsWithOtherBinding(SButton button, int skipRow)
    {
        KeybindList[] bindings =
        {
            this.mod.Config.StartKeybind,
            this.mod.Config.StopKeybind,
            this.mod.Config.SettingsKeybind,
            this.mod.Config.FishingKeybind,
        };
        int[] rows = { 0, 1, 2, 17 };

        for (int i = 0; i < bindings.Length; i++)
        {
            if (rows[i] == skipRow)
                continue;

            foreach (Keybind keybind in bindings[i].Keybinds)
            {
                foreach (SButton bound in keybind.Buttons)
                {
                    if (bound == button)
                        return true;
                }
            }
        }

        return false;
    }

    /// <summary>Cancel the pending key capture without changing anything.</summary>
    internal void CancelCapture()
    {
        this.captureRow = -1;
        this.CaptureHandledTick = Game1.ticks;
    }

    // ---------------- display helpers ----------------

    private string RowValue(int index)
    {
        ModConfig config = this.mod.Config;
        switch (index)
        {
            case 0: return config.StartKeybind.ToString();
            case 1: return config.StopKeybind.ToString();
            case 2: return config.SettingsKeybind.ToString();
            case 3: return this.OnOff(config.ScheduleEnabled);
            case 4: return ModEntry.FormatGameTime(config.ScheduleTime);
            case 5: return config.IntervalMilliseconds + " ms";
            case 6: return config.MaxActionsPerPass == 0 ? this.mod.T("settings-unlimited") : config.MaxActionsPerPass.ToString();
            case 7: return this.OnOff(config.HarvestCrops);
            case 8: return this.OnOff(config.WaterCrops);
            case 9: return this.OnOff(config.PlantSeeds);
            case 10: return this.OnOff(config.ReplaceDeadCrops);
            case 11: return this.OnOff(config.IncludeGardenPots);
            case 12: return this.OnOff(config.ShowHudMessages);
            case 13: return this.DisplayOrEmpty(config.PreferredSeedItemId);
            case 14: return this.DisplayOrEmpty(string.Join(", ", config.ExtraLocationNames));
            case 15: return this.OnOff(config.ChestOverflowEnabled);
            case 16: return config.ChestSearchRadius + " px";
            case 17: return config.FishingKeybind.ToString();
            default: return "";
        }
    }

    private string RawTextValue(int index)
    {
        ModConfig config = this.mod.Config;
        return index == 13
            ? config.PreferredSeedItemId
            : string.Join(", ", config.ExtraLocationNames);
    }

    private string DisplayOrEmpty(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? this.mod.T("settings-empty") : value;
    }

    private string OnOff(bool value)
    {
        return value ? this.mod.T("settings-on") : this.mod.T("settings-off");
    }
}
