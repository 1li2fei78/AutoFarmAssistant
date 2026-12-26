using System;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace AutoFarmAssistant;

/// <summary>
/// Minimal subset of the Generic Mod Config Menu API (spacechase0.GenericModConfigMenu).
/// Declared locally so the mod works whether or not GMCM is installed; SMAPI maps this
/// interface to the real API through its interface proxy.
/// </summary>
public interface IGenericModConfigMenuApi
{
    void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);

    void AddSectionTitle(IManifest mod, Func<string> text, Func<string>? tooltip = null);

    void AddBoolOption(
        IManifest mod,
        Func<bool> getValue,
        Action<bool> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null
    );

    void AddNumberOption(
        IManifest mod,
        Func<int> getValue,
        Action<int> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        int? min = null,
        int? max = null,
        int? interval = null,
        Func<int, string>? formatValue = null,
        string? fieldId = null
    );

    void AddTextOption(
        IManifest mod,
        Func<string> getValue,
        Action<string> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null
    );

    /// <summary>GMCM 1.12+ keybind option.</summary>
    void AddKeybindList(
        IManifest mod,
        Func<KeybindList> getValue,
        Action<KeybindList> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null
    );

    /// <summary>GMCM 1.8-1.11 keybind option, kept for backwards compatibility.</summary>
    void AddKeybind(
        IManifest mod,
        Func<KeybindList> getValue,
        Action<KeybindList> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null
    );
}
