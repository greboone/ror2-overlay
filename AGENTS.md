# AGENTS.md — Risk of Rain 2 Companion Overlay

Guidance for AI coding agents working on this repository.

## Project Overview
**RoR2 Companion** is a native Windows WPF overlay (`RoR2Companion.exe`) paired with a zero-dependency, read-only BepInEx bridge plugin (`bepinex-bridge/RoR2CompanionBridge.cs`) for **Risk of Rain 2** (Base Game + *Survivors of the Void* + *Seekers of the Storm* + *Alloyed Collective* + *Hallowed Concepts*).

## Hard Technical Constraints (Read First!)
1. **Strict C# 5.0 Syntax Only**:
   - The app compiles with the built-in Windows .NET Framework 4.x compiler (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`) so zero external SDKs are required.
   - **DO NOT** use C# 6+ features: no string interpolation (`$"..."`), no null-conditional (`?.` / `?[]`), no expression-bodied members (`=>`), no `nameof(...)`, no `out var`, no pattern matching, no auto-property initializers (`= ...;`).
   - Always use `string.Format(...)`, explicit null checks, and classic `delegate(...) { ... }`.
2. **Pure ASCII in PowerShell 5.1 Scripts (`.ps1`)**:
   - Windows PowerShell 5.1 misparses UTF-8 without BOM characters like em-dashes (`—`) or curly quotes as string terminators. Keep all `.ps1` files strictly ASCII.
3. **Zero Compile-Time `RoR2.dll` Dependency in the BepInEx Bridge**:
   - `bepinex-bridge/RoR2CompanionBridge.cs` compiles ONLY against `BepInEx.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, and `netstandard.dll`.
   - All `RoR2.*` types (`Run`, `Inventory`, `ItemCatalog`, `EquipmentCatalog`, `HUD`, `InstanceTracker`, `PauseManager`, `Language`, etc.) are resolved via runtime reflection. Never add `/reference:RoR2.dll` (avoids `HG.ReadOnlyArray<T>` C# 7.2 `ref readonly` errors and version mismatches across game patches).
4. **Performance & DWM Rules (Critical for Game FPS)**:
   - **Never call `UnityEngine.Object.FindObjectsOfType` in frequent loops** inside `RoR2CompanionBridge.cs`. Use cached references, `EventSystem.current`, `HUD.readOnlyInstanceList`, and `RoR2.InstanceTracker.GetInstancesList<T>()`.
   - Cache `ItemCatalog` metadata and `MemberInfo`/`MethodInfo` lookups statically; read inventory via `Inventory.itemAcquisitionOrder`.
   - Keep `SelectionBadgesOverlayWindow` sized tightly to the active picker bounding box (never full-screen `WS_EX_LAYERED` alpha) and reuse its pre-allocated visual pool (zero WPF control allocations per picker open).
   - Skip `MainOverlayWindow.UpdateAll` when hidden and debounce async `run_state.json` writes.

## Repository Layout
- `src/Program.cs` — App lifecycle, hotkeys (`Alt+R/S/M/L`), live snapshot routing, tray icon, and `--self-test` suite.
- `src/Models.cs` — Core enums (`DlcExpansion`, `ItemRarity`, `DisplayMode`), `SurvivorInfo`, `ItemInfo`, `RunState`, `AppSettings`.
- `src/Data/SurvivorsCatalog.cs` — All 21 survivors across all 5 expansions.
- `src/Data/ItemsCatalog.cs` — 200 items, equipments, 14 Hexes, 7 N'Tormat Pages, and Scraps.
- `src/Engine/StatsCalculator.cs` — RoR2 math + live `CharacterBody` stat overlay.
- `src/Engine/TierEngine.cs` — Survivor- & run-aware dynamic tier evaluation (`S+`, `S`, `A`, `B`, `C`, `EVITAR`).
- `src/Engine/DecisionEngine.cs` — Scrapper, Printer/Multishop, Bazaar, Death Mark, Void & Hex alerts.
- `src/LiveSync/` — `LocalBridgeServer.cs` (TCP `127.0.0.1:28942` + file fallback), `RoR2InternalMapper.cs` (EN/PT-BR/token mapping), `ScreenScannerService.cs` (Vanilla Windows OCR fallback).
- `src/UI/` — `Theme.cs`, `AssetIconLoader.cs`, `MainOverlayWindow.cs`, `MiniHudWindow.cs`, `LiveLootOverlayWindow.cs`, `SelectionBadgesOverlayWindow.cs`.
- `bepinex-bridge/RoR2CompanionBridge.cs` — Read-only BepInEx plugin + official in-game PNG texture exporter.
- `assets/ror2-companion.ico` — Multi-resolution application icon embedded into `RoR2Companion.exe`.
- `build.ps1` / `build-all.bat` — Zero-dependency compiler and one-click installer.

## Build & Verification Workflow
Always run both build and automated self-tests after code changes. If `RoR2Companion.exe` is currently open on the user's machine, compile to a temporary exe with `-OutExe`:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -OutExe .\RoR2Companion.verify.exe
.\RoR2Companion.verify.exe --self-test
Remove-Item .\RoR2Companion.verify.exe -Force
```

For full local build + BepInEx mod installation (with Risk of Rain 2 closed):
```bat
.\build-all.bat
```

## Release Workflow
Pushing a version tag (`v*`, e.g., `git tag v1.0.0 && git push origin v1.0.0`) triggers `.github/workflows/release.yml`, which compiles `RoR2Companion.exe`, runs `--self-test`, packages `RoR2Companion-<tag>-win64.zip`, and publishes a GitHub Release automatically.
