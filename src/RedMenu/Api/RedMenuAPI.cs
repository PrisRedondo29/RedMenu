using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace RedMenu.Api;

/// <summary>
/// Public soft-dependency API for Red Life mod authors to register
/// custom metadata, options, and callbacks in RedMenu.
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
        Action onSaved = null)
    {
        if (string.IsNullOrWhiteSpace(modGuid))
            throw new ArgumentException("modGuid cannot be empty.", nameof(modGuid));

        Mods[modGuid] = new RegisteredMod(
            modGuid,
            string.IsNullOrWhiteSpace(displayName) ? modGuid : displayName,
            version ?? "0.0.0",
            description ?? string.Empty,
            config,
            onSaved);
    }
}

public sealed class RegisteredMod
{
    public string Guid { get; }
    public string DisplayName { get; }
    public string Version { get; }
    public string Description { get; }
    public ConfigFile Config { get; }
    public Action OnSaved { get; }

    internal RegisteredMod(
        string guid,
        string displayName,
        string version,
        string description,
        ConfigFile config,
        Action onSaved)
    {
        Guid = guid;
        DisplayName = displayName;
        Version = version;
        Description = description;
        Config = config;
        OnSaved = onSaved;
    }
}
