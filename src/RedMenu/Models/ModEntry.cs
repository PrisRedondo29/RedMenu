using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using RedMenu.Api;

namespace RedMenu.Models;

internal enum ConfigSourceKind
{
    None,
    LiveConfigFile,
    DiskCfgFile,
    CustomApi
}

internal sealed class ModControlHint
{
    public string Key { get; }
    public string Action { get; }

    public ModControlHint(string key, string action)
    {
        Key = key ?? string.Empty;
        Action = action ?? string.Empty;
    }
}

internal sealed class ModEntry
{
    public string Guid { get; }
    public string DisplayName { get; set; }
    public string Version { get; set; }
    public string Author { get; set; }
    public string Description { get; set; }
    public string PluginLocation { get; set; }
    public ConfigFile LiveConfig { get; set; }
    public string ConfigFilePath { get; set; }
    public Action OnSaved { get; set; }
    public bool IsRegisteredViaApi { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool PendingEnabled { get; set; } = true;
    public List<ModControlHint> Controls { get; } = new();
    public List<RegisteredActionButton> Actions { get; } = new();
    public List<RegisteredCustomOption> CustomOptions { get; } = new();

    public bool CanToggleEnabled =>
        !string.IsNullOrWhiteSpace(PluginLocation) &&
        !string.Equals(Guid, Plugin.PluginGuid, StringComparison.OrdinalIgnoreCase);

    public bool IsEnableStateDirty => CanToggleEnabled && IsEnabled != PendingEnabled;

    public ConfigSourceKind ConfigSource
    {
        get
        {
            if (LiveConfig != null && LiveConfig.Count > 0)
                return ConfigSourceKind.LiveConfigFile;

            if (CustomOptions.Count > 0)
                return ConfigSourceKind.CustomApi;

            if (!string.IsNullOrWhiteSpace(ConfigFilePath) && System.IO.File.Exists(ConfigFilePath))
                return ConfigSourceKind.DiskCfgFile;

            return ConfigSourceKind.None;
        }
    }

    public bool HasEditableConfig => ConfigSource != ConfigSourceKind.None || CustomOptions.Count > 0;

    public ModEntry(string guid, string displayName, string version)
    {
        Guid = guid;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? guid : displayName;
        Version = string.IsNullOrWhiteSpace(version) ? "0.0.0" : version;
        Author = string.Empty;
        Description = string.Empty;
        PluginLocation = string.Empty;
    }
}
