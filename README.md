# RedMenu

An open-source in-game **Mod Config Menu & Mod Manager** for **Red Life** (Unity IL2CPP / BepInEx 6), inspired by *Generic Mod Config Menu* (Stardew Valley) and *Mod Menu* (Minecraft).

> **Unofficial fan project.** Not affiliated with or endorsed by Black Sea Studios.

## Planned Features

- **In-Game "Mods" Menu:** Accessible from the pause/options menu (and via configurable hotkey, default `F10`).
- **Auto-Discovery:** Automatically lists all installed BepInEx 6 plugins and renders their `Config.Bind(...)` (`.cfg`) settings without requiring changes from the original mod author.
- **Enable / Disable Mods:** Toggle mods on/off with an **Apply** confirmation dialog warning about restarting the game and unsaved progress.
- **Modder API (`RedMenuAPI`):** Optional soft-dependency API so mod authors can register custom titles, descriptions, language selectors, sliders, keybinds, and action buttons directly in the menu.
- **Multi-language UI:** English, Spanish, and Russian support.

## Requirements

- **Red Life** (Steam, Windows x64 — Unity 6000.3.23f1 IL2CPP)
- **BepInEx 6** (`Unity.IL2CPP` win-x64, e.g. `6.0.0-be.793`) + Unity libraries (`6000.3.23.zip`)
- To build from source: **.NET 8 SDK** (or .NET 6+)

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
