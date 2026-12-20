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

            if (reg.Actions != null && reg.Actions.Count > 0)
            {
                entry.Actions.Clear();
                entry.Actions.AddRange(reg.Actions);
            }

            if (reg.CustomOptions != null && reg.CustomOptions.Count > 0)
            {
                entry.CustomOptions.Clear();
                entry.CustomOptions.AddRange(reg.CustomOptions);
            }
        }

        // 3. Discover disabled plugin DLLs (*.dll.disabled) so users can re-enable them from RedMenu.
        DiscoverDisabledPlugins(byGuid, cfgFilesByName);

        // 4. Ensure disk .cfg matching and load optional redmenu.json sidecar metadata.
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
            .OrderByDescending(m => m.IsEnabled)
            .ThenBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(m => m.Guid, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static int ApplyEnableDisableChanges(IEnumerable<ModEntry> allMods)
    {
        int changed = 0;
        if (allMods == null)
            return 0;

        foreach (var mod in allMods)
        {
            if (mod == null || !mod.IsEnableStateDirty)
                continue;

            try
            {
                var currentPath = mod.PluginLocation;
                if (string.IsNullOrWhiteSpace(currentPath) || !File.Exists(currentPath))
                    continue;

                string targetPath;
                if (mod.PendingEnabled)
                {
                    if (!currentPath.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
                        continue;
                    targetPath = currentPath.Substring(0, currentPath.Length - ".disabled".Length);
                }
                else
                {
                    if (currentPath.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
                        continue;
                    targetPath = currentPath + ".disabled";
                }

                if (File.Exists(targetPath))
                    File.Delete(targetPath);

                File.Move(currentPath, targetPath);
                mod.PluginLocation = targetPath;
                mod.IsEnabled = mod.PendingEnabled;
                changed++;
                Plugin.Logger?.LogInfo($"Mod '{mod.DisplayName}' {(mod.IsEnabled ? "enabled" : "disabled")} ({Path.GetFileName(targetPath)}).");
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to toggle enabled state for '{mod.DisplayName}': {ex.Message}");
            }
        }

        return changed;
    }

    private static void DiscoverDisabledPlugins(
        Dictionary<string, ModEntry> byGuid,
        Dictionary<string, string> cfgFilesByName)
    {
        try
        {
            var pluginDir = Paths.PluginPath;
            if (string.IsNullOrWhiteSpace(pluginDir) || !Directory.Exists(pluginDir))
                return;

            foreach (var file in Directory.GetFiles(pluginDir, "*.dll.disabled", SearchOption.AllDirectories))
            {
                var fileName = Path.GetFileName(file);
                if (string.IsNullOrWhiteSpace(fileName))
                    continue;

                var dllName = fileName.Substring(0, fileName.Length - ".disabled".Length);
                var baseName = Path.GetFileNameWithoutExtension(dllName);
                if (string.IsNullOrWhiteSpace(baseName))
                    continue;

                var syntheticGuid = $"disabled:{baseName}";
                if (byGuid.ContainsKey(syntheticGuid))
                    continue;

                var entry = new ModEntry(syntheticGuid, baseName, "disabled")
                {
                    PluginLocation = file,
                    IsEnabled = false,
                    PendingEnabled = false
                };

                if (cfgFilesByName.TryGetValue(baseName, out var matchedCfg))
                    entry.ConfigFilePath = matchedCfg;

                byGuid[syntheticGuid] = entry;
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"Failed to scan disabled plugins: {ex.Message}");
        }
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
