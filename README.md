# mb_NowPlayingOverlay

A [MusicBee](https://getmusicbee.com/) plugin that displays a transparent overlay with album art, song name, and artist when a new track plays, featuring smooth fade-in/fade-out animation.

## Features

- Transparent, topmost overlay with album art, track title, and artist name
- Drop shadow on text for readability on any background
- Smooth fade-in / fade-out animation (configurable durations)
- Five position presets: Left Center (default), Right Center, Top Center, Bottom Center, Center
- Master enable/disable toggle
- Fully configurable via MusicBee plugin preferences panel:
  - Enable/disable overlay
  - Overlay position
  - Font selection via system font picker
  - Album cover size
  - Fade-in, show, and fade-out durations (milliseconds)
- Auto-detects artwork from base64-embedded data or downloaded artwork cache
- Works on the primary monitor only

## Requirements

- **MusicBee** 2.5+ (32-bit)
- **.NET Framework 4.7.2** or later
- Windows 7 or later

## Installation

1. Copy `mb_NowPlayingOverlay.dll` to MusicBee's `Plugins` folder (choose one):
   - Portable/Store install: `%AppData%\MusicBee\Plugins\mb_NowPlayingOverlay.dll`
   - Installer version: `C:\Program Files (x86)\MusicBee\Plugins\mb_NowPlayingOverlay.dll`
2. Restart MusicBee
3. Enable the plugin in **Edit → Preferences → Plugins**
4. Configure settings by clicking the plugin's **Configure** button

Settings are saved to `%AppData%\MusicBee\mb_nowplaying_overlay\settings.xml`.

## Building from source

The project targets .NET Framework 4.0 and requires only the .NET Framework runtime (no Visual Studio needed).

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86
```

The output DLL is at `bin\x86\Release\mb_NowPlayingOverlay.dll`.

## Architecture

| File | Description |
|------|-------------|
| `NowPlayingOverlay.cs` | Plugin lifecycle, MusicBee API integration, configuration panel |
| `OverlayForm.cs` | Layered window with `UpdateLayeredWindow`, animation state machine, GDI+ frame caching |
| `OverlayRenderer.cs` | Static GDI+ renderer — draws album art + title + artist onto a 32bpp ARGB bitmap |
| `PluginSettings.cs` | Settings model with XML serialization |
| `MusicBeeInterface.cs` | MusicBee plugin API contract (function pointer marshaling, enums, delegates) |

## License

MIT
