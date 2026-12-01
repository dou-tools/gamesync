<p align="center">
  <img src="GameSync.ico" width="72" height="72" alt="">
</p>

<h1 align="center">GameSync</h1>

<p align="center">
  All your PC games in one place. It finds what you have installed on Steam, Epic Games, Riot Games, Xbox and Roblox, and launches it from a single window.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 and 11">
</p>

<p align="center">
  <a href="README.es.md">Español</a>
</p>

## Features
- **One library:** brings together your Steam, Epic Games, Riot Games, Xbox (Game Pass and Microsoft Store) and Roblox games, with the cover art Steam already keeps.
- **Only games:** leaves out Windows and Store apps, Steam tools and redistributables, software such as Wallpaper Engine, DLC and half-finished installs.
- **Knows what you're playing:** after you launch a game it detects when it starts and when it closes, and marks it as open.
- **From the tray:** the games you launched with GameSync are one click away in the tray icon, without opening the window.
- **Shortcuts:** creates a shortcut per game in the folder you choose and keeps it up to date as you install and uninstall.
- **No accounts:** it doesn't sign in to anything or go online; it reads what the launchers already store on your PC.

## How to use it
1. Open GameSync. It looks for the games installed in every launcher.
2. Click a game to launch it with its launcher. Right-click to open its install folder.
3. Filter by launcher in the sidebar or search with **Ctrl+F**. **F5** searches again.
4. When you close the window, GameSync stays in the tray with your recent games.

The interface is in Spanish for now; the labels below are shown as they appear in the app.

<details>
<summary><b>How each launcher is detected</b></summary>

| Launcher | Reads from | How it tells games apart | How it launches them |
|---|---|---|---|
| **Steam** | `libraryfolders.vdf`, `appmanifest_*.acf` and `appcache/appinfo.vdf` | Game, Demo or Mod type in `appinfo.vdf`, owned (skips dependencies such as Half-Life 2: Lost Coast) and fully installed | `steam://rungameid/<appid>` |
| **Epic Games** | `C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests` | `games` category, no DLC or Unreal Engine, complete install | `com.epicgames.launcher://apps/…?action=launch` |
| **Riot Games** | `C:\ProgramData\Riot Games\Metadata` | The game folder exists (Riot keeps the settings of uninstalled games) | `RiotClientServices.exe --launch-product=… --launch-patchline=…` |
| **Xbox** | The user's installed packages | Only the ones with `MicrosoftGame.config`, which every Xbox game has and regular apps don't | `shell:AppsFolder\<app>` |
| **Roblox** | `HKCU\Software\ROBLOX Corporation` | Only Roblox Player (Roblox Studio isn't a game) | `RobloxPlayerBeta.exe` |

Steam libraries are found automatically. If one is missing, add it in **Ajustes** (Settings).

</details>

<details>
<summary><b>Open games</b></summary>

- After launching a game, GameSync looks for a process running from its install folder. If the anti-cheat blocks reading the path (as with VALORANT), it matches the executable name instead.
- The sidebar goes from **Abriendo…** (opening) to **abierto** (open) and the card shows an **Abierto** badge until the game closes.
- If it doesn't start within 5 minutes (for example, because the launcher is updating it), GameSync says it couldn't detect it.

</details>

<details>
<summary><b>Tray and starting with Windows</b></summary>

- Closing the window doesn't quit GameSync: it stays in the tray. To quit, use **Salir** (Exit) in the icon's menu.
- The menu shows the last games you launched from GameSync, which ones are open, **Abrir GameSync** (Open GameSync) and **Iniciar con Windows** (Start with Windows).
- With **Iniciar con Windows**, GameSync starts in the tray without opening the window and, if you chose a shortcuts folder, syncs it.
- Opening GameSync again brings the existing window to the front.

</details>

<details>
<summary><b>Shortcuts</b></summary>

- **Sincronizar accesos** (Sync shortcuts) creates a `.url` per Steam or Epic game and a `.lnk` per Riot, Xbox or Roblox game, with the game's icon.
- It only touches the shortcuts GameSync created: anything else in the folder is left alone. If one of your shortcuts has the same name and launches exactly the same game, GameSync takes it over.
- It removes the shortcuts of uninstalled games and disabled launchers. If a launcher fails to load, its shortcuts are kept.
- It doesn't rewrite shortcuts that are already up to date, so a folder in OneDrive isn't uploaded again on every start.

</details>

## Building
Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet run
dotnet publish -c Release
```

`dotnet publish` produces a single `publish\GameSync.exe` that doesn't need .NET installed.

Settings are stored in `%APPDATA%\GameSync` and the log in `%LOCALAPPDATA%\GameSync\logs`.
