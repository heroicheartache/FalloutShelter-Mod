# Fallout Shelter Utility Menu

Modular Unity Mono mod loaded via **UnityDoorstop v4.6.0** (`winhttp.dll` + `doorstop_config.ini`), keeping `Assembly-CSharp.dll` untouched.

## Architecture
- `Entrypoint.cs` — Doorstop entrypoint, `Assembly-CSharp` load hook, and persistent `GameObject` bootstrap
- `VaultService.cs` — Vault resources, rock clearing, grid expansion (`ConstructionGrid.Extends` + camera bounds), and emergency clearing
- `DwellerService.cs` — Dweller spawning, waiting-line transfer, XP/levels, heal/rad, happiness, and S.P.E.C.I.A.L. stats
- `RoomBuilder.cs` — Room validation, single-room placement, and coroutine multi-floor vault builder
- `MenuTheme.cs` — IMGUI styles and textures
- `VaultMenuBehaviour.cs` — Draggable 3-tab UI (`F1` / `Insert` / top-left toggle)

## Build & Deploy
```powershell
dotnet build VaultMenu.csproj -c Release
```
Copy `bin\Release\netstandard2.1\VaultMenu.dll` to:
`C:\Program Files (x86)\Steam\steamapps\common\Fallout Shelter\Mods\VaultMenu.dll`
