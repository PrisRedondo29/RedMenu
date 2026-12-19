using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using RedMenu.Api;
using RedMenu.Models;

namespace RedMenu.Services;

internal static class ModDiscoveryService
{
    public static List<ModEntry> DiscoverMods()
    {
        var byGuid = new Dictionary<string, ModEntry>(StringComparer.OrdinalIgnoreCase);
        var cfgFilesByName = IndexDiskConfigFiles();

        // 1. Discover all loaded BepInEx 6 IL2CPP plugins.
        foreach (var pluginInfo in Plugin.GetLoadedBepInExPlugins())
        {
            if (pluginInfo?.Metadata == null || string.IsNullOrWhiteSpace(pluginInfo.Metadata.GUID))
                continue;

            var guid = pluginInfo.Metadata.GUID;
            var name = string.IsNullOrWhiteSpace(pluginInfo.Metadata.Name) ? guid : pluginInfo.Metadata.Name;
            var version = pluginInfo.Metadata.Version?.ToString() ?? "0.0.0";

            var entry = new ModEntry(guid, name, version)
            {
                PluginLocation = pluginInfo.Location ?? string.Empty
            };

            if (pluginInfo.Instance is BasePlugin basePlugin && basePlugin.Config != null)
            {
                entry.LiveConfig = basePlugin.Config;
                entry.ConfigFilePath = basePlugin.Config.ConfigFilePath;
            }

            if (string.IsNullOrWhiteSpace(entry.ConfigFilePath) &&
                cfgFilesByName.TryGetValue(guid, out var matchedCfgPath))
            {
                entry.ConfigFilePath = matchedCfgPath;
            }

            byGuid[guid] = entry;
        }

        // 2. Merge explicit registrations from RedMenuAPI (can enrich metadata or add custom configs).
        foreach (var reg in RedMenuAPI.RegisteredMods)
        {
            if (reg == null || string.IsNullOrWhiteSpace(reg.Guid))
                continue;

            if (!byGuid.TryGetValue(reg.Guid, out var entry))
            {
                entry = new ModEntry(reg.Guid, reg.DisplayName, reg.Version);
                byGuid[reg.Guid] = entry;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(reg.DisplayName))
                    entry.DisplayName = reg.DisplayName;
                if (!string.IsNullOrWhiteSpace(reg.Version))
                    entry.Version = reg.Version;
            }

            entry.IsRegisteredViaApi = true;

            if (!string.IsNullOrWhiteSpace(reg.Description))
                entry.Description = reg.Description;

            if (!string.IsNullOrWhiteSpace(reg.Author))
                entry.Author = reg.Author;

            if (reg.Controls != null && reg.Controls.Count > 0)
            {
                entry.Controls.Clear();
                foreach (var kvp in reg.Controls)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Key) && !string.IsNullOrWhiteSpace(kvp.Value))
                        entry.Controls.Add(new ModControlHint(kvp.Key.Trim(), kvp.Value.Trim()));
                }
            }

            if (reg.Config != null)
            {
                entry.LiveConfig = reg.Config;
                entry.ConfigFilePath = reg.Config.ConfigFilePath;
            }
            else if (string.IsNullOrWhiteSpace(entry.ConfigFilePath) &&
                     cfgFilesByName.TryGetValue(reg.Guid, out var matchedCfgPath))
            {
                entry.ConfigFilePath = matchedCfgPath;
            }

            if (reg.OnSaved != null)
                entry.OnSaved = reg.OnSaved;
        }

        // 3. Ensure disk .cfg matching and load optional redmenu.json sidecar metadata.
        foreach (var entry in byGuid.Values)
        {
            if (string.IsNullOrWhiteSpace(entry.ConfigFilePath) &&
                cfgFilesByName.TryGetValue(entry.Guid, out var matchedCfgPath))
            {
                entry.ConfigFilePath = matchedCfgPath;
            }

            ModMetadataLoader.ApplySidecarMetadata(entry);
        }

        return byGuid.Values
            .OrderBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(m => m.Guid, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Dictionary<string, string> IndexDiskConfigFiles()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var configDir = Paths.ConfigPath;
            if (string.IsNullOrWhiteSpace(configDir) || !Directory.Exists(configDir))
                return map;

            foreach (var file in Directory.GetFiles(configDir, "*.cfg", SearchOption.TopDirectoryOnly))
            {
                var fileNameNoExt = Path.GetFileNameWithoutExtension(file);
                if (string.IsNullOrWhiteSpace(fileNameNoExt))
                    continue;

                if (string.Equals(fileNameNoExt, "BepInEx", StringComparison.OrdinalIgnoreCase))
                    continue;

                map[fileNameNoExt] = file;
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"Failed to scan BepInEx config directory: {ex.Message}");
        }

        return map;
    }
}
