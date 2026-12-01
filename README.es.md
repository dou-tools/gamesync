<p align="center">
  <img src="GameSync.ico" width="72" height="72" alt="">
</p>

<h1 align="center">GameSync</h1>

<p align="center">
  Todos tus juegos de PC en un solo lugar. Detecta lo que tenés instalado en Steam, Epic Games, Riot Games, Xbox y Roblox, y lo abre desde una sola ventana.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 y 11">
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

## Características
- **Una sola biblioteca:** junta los juegos de Steam, Epic Games, Riot Games, Xbox (Game Pass y Microsoft Store) y Roblox, con las portadas que ya guarda Steam.
- **Solo juegos:** deja afuera las apps de Windows y de la Store, las herramientas y redistribuibles de Steam, el software como Wallpaper Engine, los DLC y las instalaciones a medias.
- **Sabe qué estás jugando:** al abrir un juego detecta cuándo arranca y cuándo se cierra, y lo marca como abierto.
- **Desde la bandeja:** los juegos que abriste con GameSync quedan a un clic en el ícono de la bandeja, sin abrir la ventana.
- **Accesos directos:** crea un acceso por juego en la carpeta que elijas y lo mantiene al día cuando instalás o desinstalás.
- **Sin cuentas:** no inicia sesión en nada ni se conecta a internet; lee lo que los launchers ya guardan en tu PC.
- **En español e inglés:** usa el idioma de Windows y se puede cambiar en **Ajustes**.

## Cómo se usa
1. Abrí GameSync. Busca los juegos instalados en todos los launchers.
2. Hacé clic en un juego para abrirlo con su launcher. Con clic derecho podés abrir su carpeta de instalación.
3. Filtrá por launcher en la barra lateral o buscá con **Ctrl+F**. **F5** vuelve a buscar.
4. Al cerrar la ventana, GameSync sigue en la bandeja con tus juegos recientes.

<details>
<summary><b>Cómo detecta cada launcher</b></summary>

| Launcher | De dónde lee | Cómo distingue los juegos | Cómo los abre |
|---|---|---|---|
| **Steam** | `libraryfolders.vdf`, `appmanifest_*.acf` y `appcache/appinfo.vdf` | Tipo Game, Demo o Mod en `appinfo.vdf`, con dueño (descarta dependencias como Half-Life 2: Lost Coast) e instalado del todo | `steam://rungameid/<appid>` |
| **Epic Games** | `C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests` | Categoría `games`, sin DLC ni Unreal Engine e instalación completa | `com.epicgames.launcher://apps/…?action=launch` |
| **Riot Games** | `C:\ProgramData\Riot Games\Metadata` | La carpeta del juego existe (Riot deja la configuración de los juegos desinstalados) | `RiotClientServices.exe --launch-product=… --launch-patchline=…` |
| **Xbox** | Paquetes instalados del usuario | Solo los que traen `MicrosoftGame.config`, que tienen todos los juegos de Xbox y ninguna app común | `shell:AppsFolder\<app>` |
| **Roblox** | `HKCU\Software\ROBLOX Corporation` | Solo Roblox Player (Roblox Studio no es un juego) | `RobloxPlayerBeta.exe` |

Las bibliotecas de Steam se detectan solas. Si alguna no aparece, se agrega desde **Ajustes**.

</details>

<details>
<summary><b>Juegos abiertos</b></summary>

- Después de abrir un juego, GameSync busca un proceso que se ejecute desde la carpeta de instalación. Si el anticheat no deja leer la ruta (como pasa con VALORANT), lo reconoce por el nombre del ejecutable.
- La barra lateral pasa de **Abriendo…** a **abierto** y la tarjeta muestra la marca **Abierto** hasta que el juego se cierra.
- Si en 5 minutos no arranca (por ejemplo, porque el launcher está actualizando), avisa que no lo detectó.

</details>

<details>
<summary><b>Bandeja e inicio con Windows</b></summary>

- Cerrar la ventana no cierra GameSync: queda en la bandeja. Para salir, **Salir** en el menú del ícono.
- El menú muestra los últimos juegos que abriste desde GameSync, cuáles están abiertos, **Abrir GameSync** e **Iniciar con Windows**.
- Con **Iniciar con Windows**, GameSync arranca en la bandeja sin abrir la ventana y, si elegiste una carpeta de accesos, la sincroniza.
- Abrir GameSync otra vez trae al frente la ventana que ya está abierta.

</details>

<details>
<summary><b>Accesos directos</b></summary>

- **Sincronizar accesos** crea un `.url` por juego de Steam o Epic y un `.lnk` por juego de Riot, Xbox o Roblox, con el ícono del juego.
- Solo toca los accesos que creó GameSync: lo demás que tengas en la carpeta no se modifica. Si un acceso tuyo con el mismo nombre abre exactamente el mismo juego, lo adopta.
- Borra los accesos de juegos desinstalados o de launchers desactivados. Si un launcher falla al leerse, sus accesos se conservan.
- No reescribe los que ya están al día, así una carpeta en OneDrive no se vuelve a subir en cada inicio.

</details>

## Compilar
Requiere el [SDK de .NET 10](https://dotnet.microsoft.com/download).

```powershell
dotnet run
dotnet publish -c Release
```

`dotnet publish` genera un único `publish\GameSync.exe` que no necesita .NET instalado.

La configuración se guarda en `%APPDATA%\GameSync` y el registro en `%LOCALAPPDATA%\GameSync\logs`.
