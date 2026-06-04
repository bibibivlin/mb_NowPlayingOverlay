# Font Picker UX Improvement

**Date:** 2026-06-05
**Status:** Approved

## Problem

The plugin settings requires users to manually type a font name into a `TextBox` and set the size with a `NumericUpDown`. This is error-prone and hostile — users must know the exact font family name installed on their system.

## Solution

Replace the `TextBox` (font name) + `NumericUpDown` (font size) with a single `Button` that opens the system `FontDialog`. The button displays the currently selected font and size (e.g., "Segoe UI, 16pt"). Users pick the font family, style, and size visually from the system dialog.

## Requirements

- Replace the "Font Name:" label + TextBox + "Font Size (pt):" label + NumericUpDown (4 controls) with "Font:" label + Button (2 controls)
- Button text shows current selection: `"{FontName}, {FontSize}pt"`
- Button click opens `System.Windows.Forms.FontDialog`
- FontDialog pre-selects the currently saved font (family + size)
- FontDialog config: `ShowEffects = false`, `ShowColor = false`, `ShowApply = false`
- On OK: update `settings.FontName` and `settings.FontSize` from `dialog.Font`, update button text
- Keep existing hardcoded text styles: title always `FontStyle.Bold`, artist always `FontStyle.Regular` (FontDialog style selection is ignored)
- Store `FontSize` as `int` (round `dialog.Font.SizeInPoints`)

## Files Affected

| File | Change |
|------|--------|
| `NowPlayingOverlay.cs` | `Configure()` — replace TextBox + NumericUpDown with Button + FontDialog |
| `PluginSettings.cs` | No change — `FontName` / `FontSize` properties unchanged |
| `OverlayRenderer.cs` | No change — already reads `settings.FontName` + `settings.FontSize` |
| `OverlayForm.cs` | No change |

## UI Layout (before → after)

**Before:**
```
Label: "Font Name:"
TextBox (free text input)
Label: "Font Size (pt):"
NumericUpDown (8–72)
```

**After:**
```
Label: "Font:"
Button ("Segoe UI, 16pt")
```

Configuration panel height can be reduced from 700 to approximately 650.

## Edge Cases

- **Missing font family:** If the saved `FontName` doesn't exist on the system, `new Font(familyName, size)` returns a fallback. Let FontDialog handle it — no explicit fallback logic needed.
- **Font object disposal:** The temporary `Font` created for FontDialog initialization must be disposed after use.
- **Backward compatibility:** Existing `settings.xml` files with `FontName` + `FontSize` work unchanged.

## Dependencies

- `System.Windows.Forms.FontDialog` — available in .NET Framework 4.0
- No new external dependencies
