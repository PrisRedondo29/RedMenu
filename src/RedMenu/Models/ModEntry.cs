using System;
using BepInEx.Configuration;

namespace RedMenu.Models;

internal enum ConfigSourceKind
{
    None,
    LiveConfigFile,
    DiskCfgFile
}

internal sealed class ModEntry
{
    public string Guid { get; }
    public string DisplayName { get; set; }
    public string Version { get; set; }
    public string Description { get; set; }
    public string PluginLocation { get; set; }
    public ConfigFile LiveConfig { get; set; }
    public string ConfigFilePath { get; set; }
    public Action OnSaved { get; set; }
    public bool IsRegisteredViaApi { get; set; }

    public ConfigSourceKind ConfigSource
    {
        get
        {
            if (LiveConfig != null && LiveConfig.Count > 0)
                return ConfigSourceKind.LiveConfigFile;

            if (!string.IsNullOrWhiteSpace(ConfigFilePath) && System.IO.File.Exists(ConfigFilePath))
                return ConfigSourceKind.DiskCfgFile;

            if (LiveConfig != null)
                return ConfigSourceKind.LiveConfigFile;

            return ConfigSourceKind.None;
        }
    }

    public bool HasEditableConfig => ConfigSource != ConfigSourceKind.None;

    public ModEntry(string guid, string displayName, string version)
    {
        Guid = guid;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? guid : displayName;
        Version = string.IsNullOrWhiteSpace(version) ? "0.0.0" : version;
        Description = string.Empty;
        PluginLocation = string.Empty;
    }
}
