# AGENTS.md

## Project

MusicBee C# plugin. Builds a .NET Framework 4.0 class library (`mb_NowPlayingOverlay.dll`) that MusicBee loads at runtime.

## Environment (verified)

- **OS:** Windows 10/11
- **Build tool:** .NET Framework MSBuild 4.0 (bundled with runtime) at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe`
- **Runtime:** .NET Framework 4.7.2+ (MusicBee requires this)
- **No Visual Studio or Build Tools required** — the .NET Framework runtime includes MSBuild 4.0.

## Build

```powershell
# MSBuild is NOT in PATH by default; use the full path:
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86
```

Output DLL goes to `bin\x86\Release\mb_NowPlayingOverlay.dll`.

**Known warnings (harmless):**
- `MSB3644` — .NET 4.0 targeting pack missing, falls back to GAC; still produces correct DLL
- `MSB3270` — 64-bit MSBuild used with x86 platform target; DLL output is correct, resolves correctly at runtime in 32-bit MusicBee

## Deploy

MusicBee loads plugins from its `Plugins` folder. The location depends on installation type:

- **Portable / Microsoft Store:** `%AppData%\MusicBee\Plugins\`
- **Installer:** `C:\Program Files (x86)\MusicBee\Plugins\`

Copy `bin\x86\Release\mb_NowPlayingOverlay.dll` to the appropriate folder, then restart MusicBee.

MusicBee locks the DLL while running; close MusicBee before overwriting.

## Architecture

- **`MusicBeeInterface.cs`** — The complete MusicBee plugin API contract: delegates, enums, and the `MusicBeeApiInterface` struct. The struct uses `kernel32.dll` `CopyMemory` to marshal the raw function pointer table from native code. This file defines the API but contains no plugin logic.
- **`NowPlayingOverlay.cs`** — The plugin implementation. Contains the `Plugin` partial class with `Initialise()`, `Configure()`, `SaveSettings()`, `Close()`, `Uninstall()`, and `ReceiveNotification()` entry points. The config panel uses `TextRenderer.MeasureText` for DPI-aware layout and a system `FontDialog` for font selection.
- **`OverlayForm.cs`** — Native layered window with `UpdateLayeredWindow` for per-pixel alpha, animation state machine, GDI+ frame caching.
- **`OverlayRenderer.cs`** — Static GDI+ renderer. Draws album art + title + artist onto a 32bpp ARGB bitmap. Text uses a drop shadow (1px offset, 50% black) for readability on any background.
- **`PluginSettings.cs`** — Settings model with XML serialization. Includes `Enabled` master toggle (defaults `true` for backward compat with old config files).
- The `Plugin` class is `partial` across `NowPlayingOverlay.cs` and `MusicBeeInterface.cs` (namespace `MusicBeePlugin`).

## Key constraints

- **No direct execution.** The DLL is loaded by MusicBee; there is no `.exe` entrypoint and no meaningful way to "run" it standalone.
- **Target .NET Framework 4.0** — do not use C# language features newer than C# 4.0 (no `async`/`await`, no string interpolation, etc.) unless the project is retargeted.
- **x86 matters.** MusicBee is a 32-bit process. The x86 build configuration is the one relevant for real deployment. Test/deploy with the x86 target if using native interop features.
- **COM visibility is off** (`ComVisible(false)` in `AssemblyInfo.cs`).
- No test suite, no CI, no linting, no typecheck command exists.
- `app.config` is essentially empty; the project is a library, not an application.
