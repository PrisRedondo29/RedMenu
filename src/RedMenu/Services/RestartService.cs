using System;
using System.Diagnostics;
using System.IO;
using BepInEx;
using UnityEngine;

namespace RedMenu.Services;

internal static class RestartService
{
    public static void RestartGame()
    {
        try
        {
            var target = ResolveRelaunchTarget();
            if (string.IsNullOrWhiteSpace(target))
            {
                Plugin.Logger?.LogError("Could not determine relaunch target for Red Life. Quitting without relaunch.");
                Application.Quit();
                return;
            }

            Plugin.Logger?.LogInfo($"Scheduling game restart via: {target}");

            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c timeout /t 2 /nobreak >nul & start \"\" \"{target}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            Process.Start(psi);
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogError($"Failed to schedule game restart: {ex}");
        }

        Application.Quit();
    }

    private static string ResolveRelaunchTarget()
    {
        var steamAppId = TryGetSteamAppId();
        if (!string.IsNullOrEmpty(steamAppId))
            return $"steam://rungameid/{steamAppId}";

        if (!string.IsNullOrWhiteSpace(Paths.ExecutablePath) && File.Exists(Paths.ExecutablePath))
            return Paths.ExecutablePath;

        try
        {
            var exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (!string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath))
                return exePath;
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"Failed to resolve current executable path: {ex.Message}");
        }

        return null;
    }

    private static string TryGetSteamAppId()
    {
        var envAppId = Environment.GetEnvironmentVariable("SteamAppId");
        if (IsValidNumericId(envAppId))
            return envAppId.Trim();

        try
        {
            if (!string.IsNullOrWhiteSpace(Paths.GameRootPath))
            {
                var appIdFile = Path.Combine(Paths.GameRootPath, "steam_appid.txt");
                if (File.Exists(appIdFile))
                {
                    var content = File.ReadAllText(appIdFile).Trim();
                    if (IsValidNumericId(content))
                        return content;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"Failed to read steam_appid.txt: {ex.Message}");
        }

        return null;
    }

    private static bool IsValidNumericId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var trimmed = value.Trim();
        return uint.TryParse(trimmed, out var id) && id > 0;
    }
}
