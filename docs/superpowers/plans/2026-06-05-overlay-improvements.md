# Overlay Improvements Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add text drop shadow, master enable toggle, and fix settings panel spacing for the NowPlayingOverlay plugin.

**Architecture:** Three independent changes across three files. PluginSettings gets a new bool property; NowPlayingOverlay gets a CheckBox control, early-return guard, and adjusted spacing; OverlayRenderer draws a shadow pass before the foreground text.

**Tech Stack:** C# 4.0, .NET Framework 4.0, Windows Forms (System.Windows.Forms, System.Drawing)

**Note:** No test suite exists for this project. Verification is build-only: `& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86`

---

### Task 1: Fix settings panel spacing

**Files:**
- Modify: `NowPlayingOverlay.cs:53,41,43`

- [ ] **Step 1: Change row spacing from 48 to 56**

In `NowPlayingOverlay.cs`, line 53, change:
```csharp
int spacing = 48;
```
to:
```csharp
int spacing = 56;
```

- [ ] **Step 2: Increase ConfigurationPanelHeight for new spacing**

Current height 350 was for 7 rows at 48px spacing. With 8 rows at 56px after the toggle is added (Task 3), the panel needs to be taller. Set it now to avoid a mid-stream height issue.

In `NowPlayingOverlay.cs`, line 41, change:
```csharp
about.ConfigurationPanelHeight = 350;
```
to:
```csharp
about.ConfigurationPanelHeight = 460;
```

- [ ] **Step 3: Build and verify**

Run:
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86
```
Expected: Build succeeds. Warnings MSB3644 and MSB3270 are harmless and expected.

- [ ] **Step 4: Commit**

```bash
git add NowPlayingOverlay.cs
git commit -m "fix: increase settings panel row spacing from 48 to 56"
```

---

### Task 2: Add text drop shadow for readability

**Files:**
- Modify: `OverlayRenderer.cs:68-72`

- [ ] **Step 1: Add shadow brush and shadow DrawString calls**

In `OverlayRenderer.cs`, replace lines 68-72:

```csharp
int titleX = (windowWidth - (int)titleSize.Width) / 2;
g.DrawString(safeTitle, titleFont, Brushes.White, titleX, yOffset);

int artistX = (windowWidth - (int)artistSize.Width) / 2;
g.DrawString(safeArtist, artistFont, Brushes.White, artistX, yOffset + titleSize.Height + textSpacing);
```

with:

```csharp
int titleX = (windowWidth - (int)titleSize.Width) / 2;
int artistX = (windowWidth - (int)artistSize.Width) / 2;
int artistY = (int)(yOffset + titleSize.Height + textSpacing);

using (Brush shadowBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
{
    g.DrawString(safeTitle, titleFont, shadowBrush, titleX + 1, yOffset + 1);
    g.DrawString(safeArtist, artistFont, shadowBrush, artistX + 1, artistY + 1);
}

g.DrawString(safeTitle, titleFont, Brushes.White, titleX, yOffset);
g.DrawString(safeArtist, artistFont, Brushes.White, artistX, artistY);
```

- [ ] **Step 2: Build and verify**

Run:
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86
```
Expected: Build succeeds.

- [ ] **Step 3: Commit**

```bash
git add OverlayRenderer.cs
git commit -m "feat: add drop shadow to overlay text for readability"
```

---

### Task 3: Add master enable/disable toggle

**Files:**
- Modify: `PluginSettings.cs:17-25`
- Modify: `NowPlayingOverlay.cs:57-63,139-147,238-239`

- [ ] **Step 1: Add Enabled property to PluginSettings**

In `PluginSettings.cs`, after the `FadeOutMs` property (line 24), add:

```csharp
public bool Enabled { get; set; }
```

In the constructor (lines 27-34), add after the `FadeOutMs = 500;` line:

```csharp
Enabled = true;
```

- [ ] **Step 2: Build and verify settings change**

Run:
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86
```
Expected: Build succeeds.

- [ ] **Step 3: Add CheckBox control to Configure() in NowPlayingOverlay.cs**

Add the checkbox as the first control in the config panel. Insert before the `Label lblPosition` block (before line 55 in the original, now shifted). The checkbox gets `y = 0` like the first row, uses `spacing` on its y increment:

```csharp
CheckBox chkEnabled = new CheckBox();
chkEnabled.AutoSize = true;
chkEnabled.Location = new Point(0, y + 4);
chkEnabled.Text = "Enable overlay";
chkEnabled.Checked = settings.Enabled;
y += spacing;
```

- [ ] **Step 4: Register the checkbox in Controls and Tag**

Add `chkEnabled` to the `configPanel.Controls.AddRange(...)` array (the first element in the list on lines 139-147, before `lblPosition`):

```csharp
configPanel.Controls.AddRange(new Control[] {
    chkEnabled,
    lblPosition, cmbPosition,
    lblFont, txtFont,
    lblFontSize, numFontSize,
    lblCoverSize, numCoverSize,
    lblFadeIn, numFadeIn,
    lblShow, numShow,
    lblFadeOut, numFadeOut
});
```

Add the Tag setter after the other Tags (after line 162):

```csharp
chkEnabled.Tag = new Action<PluginSettings>((s) =>
    s.Enabled = chkEnabled.Checked);
```

- [ ] **Step 5: Add early-return guard in ShowNowPlayingOverlay()**

In `NowPlayingOverlay.cs`, at the beginning of the `ShowNowPlayingOverlay()` method body (line 238, after the opening brace and before the existing `try` block on line 240), add:

```csharp
if (!settings.Enabled)
    return;
```

- [ ] **Step 6: Build and verify**

Run:
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86
```
Expected: Build succeeds.

- [ ] **Step 7: Commit**

```bash
git add PluginSettings.cs NowPlayingOverlay.cs
git commit -m "feat: add master enable/disable toggle for overlay"
```
