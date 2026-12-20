# RedMenu

An open-source in-game **Mod Config Menu & Mod Manager** for **Red Life** (Unity IL2CPP / BepInEx 6), inspired by *Generic Mod Config Menu* (Stardew Valley) and *Mod Menu* (Minecraft).

> **Unofficial fan project.** Not affiliated with or endorsed by Black Sea Studios.

## Features

- **Native-Style `MODS` Button:** Integrated directly into Red Life's Main Menu and Pause Menu (also toggleable with `F10`, configurable).
- **Auto-Discovery:** Automatically lists all installed BepInEx 6 IL2CPP plugins and renders their `Config.Bind(...)` (`.cfg`) settings without requiring any code changes.
- **Enable / Disable Mods:** Toggle mods on or off (`.dll` ↔ `.dll.disabled`) directly from the UI, applied safely with a confirmation dialog before restarting.
- **Interactive Keybind Capture:** Click any keybind setting and press a key (or `Esc` to cancel) instead of typing Unity `KeyCode` names by hand.
- **Reset to Defaults & Restart Badges:** Reset individual options or an entire mod back to defaults, with clear `[Restart required]` indicators.
- **Modder API (`RedMenuAPI`):** Optional soft-dependency API to register custom toggles, dropdowns, sliders, keybinds, and clickable action buttons — even without a `ConfigFile`.
- **Multi-language UI:** English (`EN`), Spanish (`ES`), and Russian (`RU`).

## Requirements

- **Red Life** (Steam, Windows x64 — Unity `6000.3.23f1` IL2CPP)
- **BepInEx 6** (`Unity.IL2CPP` win-x64, e.g. `6.0.0-be.793`) + Unity libraries (`6000.3.23.zip`)

## Installation

1. Download the latest `RedMenu-*.zip` from [Releases](https://github.com/PrisRedondo29/RedMenu/releases/latest).
2. Extract it directly into your **Red Life** folder (where `Red Life.exe` is located), merging the `BepInEx` folder.
3. Launch the game and click **MODS** (or press `F10`).

---

## For Modders: Integrating with RedMenu

RedMenu supports three integration levels — pick whichever fits your mod best:

### 1. Zero Code (Automatic)
If your mod uses BepInEx's `Config.Bind(...)`, RedMenu discovers and renders all your settings automatically (`bool`, `int`, `float`, `enum`, `AcceptableValueList`, `AcceptableValueRange`, and keybinds).

### 2. Zero C# Dependency (`*.redmenu.json` sidecar)
Drop a `<YourMod>.redmenu.json` next to your `.dll` in `BepInEx/plugins/` to show author, description, and control hints without touching C#:

```json
{
  "displayName": "My Cool Mod",
  "author": "YourName",
  "description": "Adds a wall clock to the house.",
  "controls": {
    "K": "Check pocket watch",
    "Ctrl+F7": "Open diagnostics"
  }
}
```

### 3. Soft Dependency API (`RedMenuAPI`)
Use `[BepInDependency("com.redmenu.redlife", DependencyFlags.SoftDependency)]` and isolate API calls with `[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]` so your mod **never crashes** when a player doesn't have RedMenu installed:

```csharp
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using RedMenu.Api;

[BepInPlugin("com.example.mymod", "My Mod", "1.0.0")]
[BepInDependency("com.redmenu.redlife", BepInDependency.DependencyFlags.SoftDependency)]
public class MyPlugin : BasePlugin
{
    private string _language = "EN";
    private bool _showOverlay = true;

    public override void Load()
    {
        if (RedMenuCompat.IsAvailable)
            RedMenuCompat.Register(this);
    }

    internal static class RedMenuCompat
    {
        public static bool IsAvailable =>
            IL2CPPChainloader.Instance?.Plugins?.ContainsKey("com.redmenu.redlife") == true;

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void Register(MyPlugin plugin)
        {
            const string guid = "com.example.mymod";

            RedMenuAPI.RegisterMod(
                guid,
                displayName: "My Mod",
                version: "1.0.0",
                author: "YourName",
                description: "Example RedMenu integration.",
                config: plugin.Config);

            // Dynamic dropdown (no ConfigFile needed)
            RedMenuAPI.AddDropdown(
                guid, "General", "Language",
                new[] { "EN", "ES", "RU" },
                getValue: () => plugin._language,
                setValue: val => plugin._language = val,
                defaultValue: "EN",
                description: "Mod UI language.");

            // Dynamic toggle
            RedMenuAPI.AddToggle(
                guid, "General", "ShowOverlay",
                getValue: () => plugin._showOverlay,
                setValue: val => plugin._showOverlay = val,
                defaultValue: true,
                description: "Show on-screen HUD.");

            // Clickable action button
            RedMenuAPI.AddActionButton(
                guid,
                label: "Rescan Now",
                onClick: () => plugin.Log.LogInfo("Rescan triggered from RedMenu!"),
                description: "Runs an immediate scan without memorizing hotkeys.");
        }
    }
}
```

---

## Building from Source

This repository contains **only RedMenu's own source code** — no game DLLs or BepInEx files are included.

```powershell
dotnet build src/RedMenu/RedMenu.csproj -c Release -p:RedLifeDir="D:\Steam\steamapps\common\Red Life"
```

To automatically copy `RedMenu.dll` into `BepInEx\plugins\RedMenu\`:

```powershell
dotnet build src/RedMenu/RedMenu.csproj -c Release -p:RedLifeDir="D:\Steam\steamapps\common\Red Life" -p:CopyToPlugins=true
```

## Contributing

Forks, issues, translations, and Pull Requests are very welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) first.

## License

[MIT](LICENSE)
