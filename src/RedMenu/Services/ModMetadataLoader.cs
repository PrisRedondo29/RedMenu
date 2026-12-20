using System;
using System.IO;
using System.Text.Json;
using BepInEx;
using RedMenu.Models;

namespace RedMenu.Services;

/// <summary>
/// Loads optional zero-dependency metadata sidecars (*.redmenu.json or redmenu.json)
/// so mod authors or users can provide descriptions, authors, and read-only control hints
/// even for mods that have no .cfg settings.
/// </summary>
internal static class ModMetadataLoader
{
    public static void ApplySidecarMetadata(ModEntry entry)
    {
        if (entry == null)
            return;

        var path = FindMetadataFile(entry);
        if (string.IsNullOrEmpty(path))
            return;

        try
        {
            var json = File.ReadAllText(path);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return;

            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name.Equals("displayName", StringComparison.OrdinalIgnoreCase) &&
                    prop.Value.ValueKind == JsonValueKind.String &&
                    !entry.IsRegisteredViaApi)
                {
                    var name = prop.Value.GetString();
                    if (!string.IsNullOrWhiteSpace(name))
                        entry.DisplayName = name.Trim();
                }
                else if (prop.Name.Equals("author", StringComparison.OrdinalIgnoreCase) &&
                         prop.Value.ValueKind == JsonValueKind.String &&
                         string.IsNullOrWhiteSpace(entry.Author))
                {
                    entry.Author = prop.Value.GetString()?.Trim() ?? string.Empty;
                }
                else if (prop.Name.Equals("description", StringComparison.OrdinalIgnoreCase) &&
                         prop.Value.ValueKind == JsonValueKind.String &&
                         string.IsNullOrWhiteSpace(entry.Description))
                {
                    entry.Description = prop.Value.GetString()?.Trim() ?? string.Empty;
                }
                else if (prop.Name.Equals("controls", StringComparison.OrdinalIgnoreCase) &&
                         prop.Value.ValueKind == JsonValueKind.Object &&
                         entry.Controls.Count == 0)
                {
                    foreach (var ctrl in prop.Value.EnumerateObject())
                    {
                        if (ctrl.Value.ValueKind == JsonValueKind.String)
                        {
                            var action = ctrl.Value.GetString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(ctrl.Name) && !string.IsNullOrWhiteSpace(action))
                                entry.Controls.Add(new ModControlHint(ctrl.Name.Trim(), action));
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"Failed to parse RedMenu metadata '{path}': {ex.Message}");
        }
    }

    private static string FindMetadataFile(ModEntry entry)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(entry.PluginLocation) && File.Exists(entry.PluginLocation))
            {
                var dir = Path.GetDirectoryName(entry.PluginLocation);
                var baseName = Path.GetFileNameWithoutExtension(entry.PluginLocation);

                if (!string.IsNullOrEmpty(dir))
                {
                    var namedSidecar = Path.Combine(dir, $"{baseName}.redmenu.json");
                    if (File.Exists(namedSidecar))
                        return namedSidecar;

                    // Only check generic redmenu.json when the plugin lives in its own subfolder.
                    var pluginsRoot = Path.GetFullPath(Paths.PluginPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    var normalizedDir = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (!string.Equals(pluginsRoot, normalizedDir, StringComparison.OrdinalIgnoreCase))
                    {
                        var folderSidecar = Path.Combine(dir, "redmenu.json");
                        if (File.Exists(folderSidecar))
                            return folderSidecar;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(Paths.ConfigPath) && !string.IsNullOrWhiteSpace(entry.Guid))
            {
                var configSidecar = Path.Combine(Paths.ConfigPath, $"{entry.Guid}.redmenu.json");
                if (File.Exists(configSidecar))
                    return configSidecar;
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"Failed searching metadata for '{entry.Guid}': {ex.Message}");
        }

        return null;
    }
}
