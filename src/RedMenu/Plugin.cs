using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using RedMenu.Api;
using RedMenu.UI;

namespace RedMenu;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "com.redmenu.redlife";
    public const string PluginName = "RedMenu";
    public const string PluginVersion = "0.2.0";

    internal static ManualLogSource Logger { get; private set; } = null!;
    internal static ConfigEntry<string> UiLanguage { get; private set; } = null!;
    internal static ConfigEntry<string> ToggleHotkey { get; private set; } = null!;

    public override void Load()
    {
        Logger = Log;

        UiLanguage = Config.Bind(
            "General",
            "Language",
            "AUTO",
            new ConfigDescription(
                "UI language for RedMenu (AUTO follows Red Life's language).",
                new AcceptableValueList<string>("AUTO", "EN", "ES", "RU")));

        ToggleHotkey = Config.Bind(
            "General",
            "ToggleHotkey",
            "F10",
            "Keyboard shortcut to open/close RedMenu.");

        // Register RedMenu itself via the public API as a reference example.
        RedMenuAPI.RegisterMod(
            PluginGuid,
            PluginName,
            PluginVersion,
            description: "In-game mod config menu and mod manager for Red Life.",
            config: Config);

        AddComponent<RedMenuBehaviour>();

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded. Press {ToggleHotkey.Value} in-game to open the mod menu.");
    }

    /// <summary>
    /// Discovers all loaded BepInEx IL2CPP plugins so RedMenu can list them
    /// automatically even if they do not explicitly call RedMenuAPI.
    /// </summary>
    internal static IReadOnlyList<PluginInfo> GetLoadedBepInExPlugins()
    {
        var list = new List<PluginInfo>();
        if (IL2CPPChainloader.Instance?.Plugins == null)
            return list;

        foreach (var kvp in IL2CPPChainloader.Instance.Plugins)
        {
            if (kvp.Value != null)
                list.Add(kvp.Value);
        }

        return list;
    }
}
