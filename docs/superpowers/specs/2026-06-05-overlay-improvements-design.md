# Design: Now Playing Overlay Improvements

**Date:** 2026-06-05
**Status:** Approved

## Overview

Three targeted improvements to the MusicBee NowPlayingOverlay plugin:
1. Text readability — add drop shadow to text for visibility on any background
2. Master enable/disable toggle — allow users to turn the overlay on/off from settings
3. Settings panel spacing — fix overlapping labels and controls

## 1. Text Drop Shadow

**File:** `OverlayRenderer.cs`

**Current:** Both title and artist are drawn with `Brushes.White`, which is unreadable on light backgrounds.

**Change:** Before drawing white text, draw the same text at offset (1, 1) using a semi-transparent black brush (`Color.FromArgb(128, 0, 0, 0)`) to create a drop shadow effect.

```
// Shadow pass
shadowBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0))
g.DrawString(title, titleFont, shadowBrush, x + 1, y + 1)
g.DrawString(artist, artistFont, shadowBrush, x + 1, y + 1)

// Foreground pass
g.DrawString(title, titleFont, Brushes.White, x, y)
g.DrawString(artist, artistFont, Brushes.White, x, y)
```

The shadow brush must be disposed after use.

## 2. Master Enable Toggle

**File:** `PluginSettings.cs`

- Add `bool Enabled { get; set; }` property, default `true`
- Old config files (no `<Enabled>` element) are safe: `XmlSerializer` only sets properties present in the XML, so the constructor's `true` default is preserved

**File:** `NowPlayingOverlay.cs`

- In `Configure()`: add a `CheckBox` control as the first row, labeled "Enable overlay", bound to `settings.Enabled`
- In `ShowNowPlayingOverlay()`: add early return guard at method entry:
  ```
  if (!settings.Enabled) return;
  ```
- Increase `ConfigurationPanelHeight` from 350 to 446:
  - `spacing` change (48→56) adds 8 × 7 rows = 56
  - New checkbox row adds 56
  - Total: 8 rows × 56px spacing = 448, plus margin → 460

**Behavior:** When disabled, the toggle only prevents new overlays from appearing; any overlay already showing will complete its natural fade-out cycle.

## 3. Settings Panel Spacing

**File:** `NowPlayingOverlay.cs`

- Change `spacing` literal from `48` to `56`
- This gives 10px clearance between the bottom of one control and the label of the next row (56 − 46 = 10px), sufficient to prevent overlap even with wrapped labels

## Impact Summary

| File | Changes |
|------|---------|
| `OverlayRenderer.cs` | Add shadow brush + extra `DrawString` calls per text element |
| `PluginSettings.cs` | Add `Enabled` property (1 line) |
| `NowPlayingOverlay.cs` | Add checkbox, guard check, adjust spacing + panel height |

**Backward compatibility:** XML serialization handles missing `<Enabled>` gracefully (defaults `true`). No breaking changes.
