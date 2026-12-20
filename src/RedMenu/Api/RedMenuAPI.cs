using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;

namespace RedMenu.Api;

/// <summary>
/// Public soft-dependency API for Red Life mod authors to register
/// metadata, dynamic options (get/set), keybinds, and action buttons in RedMenu.
/// </summary>
public static class RedMenuAPI
{
    private static readonly Dictionary<string, RegisteredMod> Mods = new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyCollection<RegisteredMod> RegisteredMods => Mods.Values;

    /// <summary>
    /// Register a mod with RedMenu. Optional — mods using BepInEx Config.Bind
    /// are also discovered automatically.
    /// </summary>
    public static void RegisterMod(
        string modGuid,
        string displayName,
        string version,
        string description = "",
        ConfigFile config = null,
        Action onSaved = null,
        string author = "",
        IReadOnlyDictionary<string, string> controls = null)
    {
        if (string.IsNullOrWhiteSpace(modGuid))
            throw new ArgumentException("modGuid cannot be empty.", nameof(modGuid));

        var mod = GetOrCreate(modGuid);
        if (!string.IsNullOrWhiteSpace(displayName))
            mod.DisplayName = displayName;
        if (!string.IsNullOrWhiteSpace(version))
            mod.Version = version;
        if (!string.IsNullOrWhiteSpace(description))
            mod.Description = description;
        if (!string.IsNullOrWhiteSpace(author))
            mod.Author = author;
        if (config != null)
            mod.Config = config;
        if (onSaved != null)
            mod.OnSaved = onSaved;
        if (controls != null)
            mod.Controls = controls;
    }

    /// <summary>
    /// Adds a clickable action button to a mod's page (e.g. "Rescan Now", "Export JSON", "Reset Position").
    /// </summary>
    public static void AddActionButton(
        string modGuid,
        string label,
        Action onClick,
        string section = "Actions",
        string description = "")
    {
        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(label) || onClick == null)
            return;

        var mod = GetOrCreate(modGuid);
        mod.Actions.RemoveAll(a => string.Equals(a.Label, label, StringComparison.OrdinalIgnoreCase));
        mod.Actions.Add(new RegisteredActionButton(
            string.IsNullOrWhiteSpace(section) ? "Actions" : section.Trim(),
            label.Trim(),
            description ?? string.Empty,
            onClick));
    }

    /// <summary>
    /// Registers a boolean toggle backed by custom get/set lambdas (no ConfigFile required).
    /// </summary>
    public static void AddToggle(
        string modGuid,
        string section,
        string key,
        Func<bool> getValue,
        Action<bool> setValue,
        bool? defaultValue = null,
        string description = "",
        bool requiresRestart = false)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(key) || getValue == null || setValue == null)
            return;

        AddOrReplaceOption(modGuid, new RegisteredCustomOption(
            section,
            key,
            RegisteredOptionKind.Bool,
            description,
            () => getValue() ? "true" : "false",
            val => setValue(string.Equals(val, "true", StringComparison.OrdinalIgnoreCase)),
            defaultValue.HasValue ? (defaultValue.Value ? "true" : "false") : null,
            requiresRestart));
    }

    /// <summary>
    /// Registers a multi-choice selector (e.g. Language: EN / ES / RU) backed by get/set lambdas.
    /// </summary>
    public static void AddDropdown(
        string modGuid,
        string section,
        string key,
        string[] choices,
        Func<string> getValue,
        Action<string> setValue,
        string defaultValue = null,
        string description = "",
        bool requiresRestart = false)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(key) ||
            choices == null || choices.Length == 0 || getValue == null || setValue == null)
        {
            return;
        }

        AddOrReplaceOption(modGuid, new RegisteredCustomOption(
            section,
            key,
            RegisteredOptionKind.Choice,
            description,
            () => getValue() ?? choices[0],
            val => setValue(val ?? choices[0]),
            defaultValue,
            requiresRestart)
        {
            AcceptableValues = choices
        });
    }

    /// <summary>
    /// Registers a floating-point range option backed by get/set lambdas.
    /// </summary>
    public static void AddSlider(
        string modGuid,
        string section,
        string key,
        float min,
        float max,
        Func<float> getValue,
        Action<float> setValue,
        float? defaultValue = null,
        string description = "",
        bool requiresRestart = false)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(key) || getValue == null || setValue == null)
            return;

        AddOrReplaceOption(modGuid, new RegisteredCustomOption(
            section,
            key,
            RegisteredOptionKind.Float,
            description,
            () => getValue().ToString("0.###", CultureInfo.InvariantCulture),
            val =>
            {
                if (float.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                    setValue(Math.Clamp(parsed, min, max));
            },
            defaultValue.HasValue ? defaultValue.Value.ToString("0.###", CultureInfo.InvariantCulture) : null,
            requiresRestart)
        {
            HasRange = true,
            MinValue = min,
            MaxValue = max
        });
    }

    /// <summary>
    /// Registers an integer range option backed by get/set lambdas.
    /// </summary>
    public static void AddIntSlider(
        string modGuid,
        string section,
        string key,
        int min,
        int max,
        Func<int> getValue,
        Action<int> setValue,
        int? defaultValue = null,
        string description = "",
        bool requiresRestart = false)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(key) || getValue == null || setValue == null)
            return;

        AddOrReplaceOption(modGuid, new RegisteredCustomOption(
            section,
            key,
            RegisteredOptionKind.Int,
            description,
            () => getValue().ToString(CultureInfo.InvariantCulture),
            val =>
            {
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                    setValue(Math.Clamp(parsed, min, max));
            },
            defaultValue.HasValue ? defaultValue.Value.ToString(CultureInfo.InvariantCulture) : null,
            requiresRestart)
        {
            HasRange = true,
            MinValue = min,
            MaxValue = max
        });
    }

    /// <summary>
    /// Registers a free-form text option backed by get/set lambdas.
    /// </summary>
    public static void AddText(
        string modGuid,
        string section,
        string key,
        Func<string> getValue,
        Action<string> setValue,
        string defaultValue = null,
        string description = "",
        bool requiresRestart = false)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(key) || getValue == null || setValue == null)
            return;

        AddOrReplaceOption(modGuid, new RegisteredCustomOption(
            section,
            key,
            RegisteredOptionKind.Text,
            description,
            () => getValue() ?? string.Empty,
            val => setValue(val ?? string.Empty),
            defaultValue,
            requiresRestart));
    }

    /// <summary>
    /// Registers an interactive KeyCode keybind option backed by get/set lambdas.
    /// </summary>
    public static void AddKeybind(
        string modGuid,
        string section,
        string key,
        Func<string> getValue,
        Action<string> setValue,
        string defaultValue = null,
        string description = "",
        bool requiresRestart = false)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(key) || getValue == null || setValue == null)
            return;

        AddOrReplaceOption(modGuid, new RegisteredCustomOption(
            section,
            key,
            RegisteredOptionKind.Keybind,
            description,
            () => getValue() ?? string.Empty,
            val => setValue(val ?? string.Empty),
            defaultValue,
            requiresRestart));
    }

    private static RegisteredMod GetOrCreate(string modGuid)
    {
        if (!Mods.TryGetValue(modGuid, out var mod))
        {
            mod = new RegisteredMod(modGuid);
            Mods[modGuid] = mod;
        }
        return mod;
    }

    private static void AddOrReplaceOption(string modGuid, RegisteredCustomOption option)
    {
        var mod = GetOrCreate(modGuid);
        mod.CustomOptions.RemoveAll(o =>
            string.Equals(o.Section, option.Section, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(o.Key, option.Key, StringComparison.OrdinalIgnoreCase));
        mod.CustomOptions.Add(option);
    }
}

public enum RegisteredOptionKind
{
    Text,
    Bool,
    Int,
    Float,
    Choice,
    Keybind
}

public sealed class RegisteredActionButton
{
    public string Section { get; }
    public string Label { get; }
    public string Description { get; }
    public Action OnClick { get; }

    internal RegisteredActionButton(string section, string label, string description, Action onClick)
    {
        Section = section;
        Label = label;
        Description = description;
        OnClick = onClick;
    }
}

public sealed class RegisteredCustomOption
{
    public string Section { get; }
    public string Key { get; }
    public RegisteredOptionKind Kind { get; }
    public string Description { get; }
    public Func<string> Getter { get; }
    public Action<string> Setter { get; }
    public string DefaultValue { get; }
    public bool RequiresRestart { get; }
    public string[] AcceptableValues { get; set; }
    public bool HasRange { get; set; }
    public double MinValue { get; set; }
    public double MaxValue { get; set; }

    internal RegisteredCustomOption(
        string section,
        string key,
        RegisteredOptionKind kind,
        string description,
        Func<string> getter,
        Action<string> setter,
        string defaultValue,
        bool requiresRestart)
    {
        Section = string.IsNullOrWhiteSpace(section) ? "General" : section.Trim();
        Key = key.Trim();
        Kind = kind;
        Description = description ?? string.Empty;
        Getter = getter;
        Setter = setter;
        DefaultValue = defaultValue;
        RequiresRestart = requiresRestart;
    }
}

public sealed class RegisteredMod
{
    public string Guid { get; }
    public string DisplayName { get; internal set; }
    public string Version { get; internal set; }
    public string Description { get; internal set; }
    public string Author { get; internal set; }
    public ConfigFile Config { get; internal set; }
    public Action OnSaved { get; internal set; }
    public IReadOnlyDictionary<string, string> Controls { get; internal set; }
    public List<RegisteredActionButton> Actions { get; } = new();
    public List<RegisteredCustomOption> CustomOptions { get; } = new();

    internal RegisteredMod(string guid)
    {
        Guid = guid;
        DisplayName = string.Empty;
        Version = string.Empty;
        Description = string.Empty;
        Author = string.Empty;
    }
}
