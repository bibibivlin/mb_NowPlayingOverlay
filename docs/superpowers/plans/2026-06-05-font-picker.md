# Font Picker UX Improvement — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the manual font name TextBox + font size NumericUpDown with a single Button that opens the system FontDialog.

**Architecture:** Modify only `NowPlayingOverlay.cs:Configure()`. Replace 4 controls (2 labels + TextBox + NumericUpDown) with 2 controls (label + Button). The button click handler opens `System.Windows.Forms.FontDialog`, pre-selected with the current font, and writes directly to `settings.FontName` / `settings.FontSize` on OK.

**Tech Stack:** .NET Framework 4.0, System.Windows.Forms

---

## File Structure

| File | Responsibility | Change |
|------|---------------|--------|
| `NowPlayingOverlay.cs` | Plugin lifecycle, config panel UI | Modify `Configure()` — swap font controls |
| `PluginSettings.cs` | Settings model | No change |
| `OverlayRenderer.cs` | Bitmap rendering | No change |

---

### Task 1: Replace font name TextBox + font size NumericUpDown with font picker Button

**Files:**
- Modify: `NowPlayingOverlay.cs:79-101` (remove old font controls)
- Modify: `NowPlayingOverlay.cs:158-176` (update control list and Tag actions)
- Modify: `NowPlayingOverlay.cs:41` (adjust ConfigurationPanelHeight)

- [ ] **Step 1: Remove the old font name and font size controls**

In `NowPlayingOverlay.cs`, replace lines 79–101 (the `lblFont` label, `txtFont` TextBox, `lblFontSize` label, `numFontSize` NumericUpDown) with a single "Font:" label and a Button.

Delete these lines:
```csharp
                Label lblFont = new Label();
                lblFont.AutoSize = true;
                lblFont.Location = new Point(0, y + 4);
                lblFont.Text = "Font Name:";
                y += labelRow;

                TextBox txtFont = new TextBox();
                txtFont.Bounds = new Rectangle(0, y + 2, panelW, 22);
                txtFont.Text = settings.FontName;
                y += ctrlRow;

                Label lblFontSize = new Label();
                lblFontSize.AutoSize = true;
                lblFontSize.Location = new Point(0, y + 4);
                lblFontSize.Text = "Font Size (pt):";
                y += labelRow;

                NumericUpDown numFontSize = new NumericUpDown();
                numFontSize.Bounds = new Rectangle(0, y + 2, panelW, 22);
                numFontSize.Minimum = 8;
                numFontSize.Maximum = 72;
                numFontSize.Value = settings.FontSize;
                y += ctrlRow;
```

Insert in their place:
```csharp
                Label lblFont = new Label();
                lblFont.AutoSize = true;
                lblFont.Location = new Point(0, y + 4);
                lblFont.Text = "Font:";
                y += labelRow;

                Button btnFont = new Button();
                btnFont.Bounds = new Rectangle(0, y + 2, panelW, 22);
                btnFont.Text = settings.FontName + ", " + settings.FontSize + "pt";
                btnFont.Click += (sender, e) =>
                {
                    using (FontDialog fontDialog = new FontDialog())
                    {
                        fontDialog.ShowEffects = false;
                        fontDialog.ShowColor = false;
                        fontDialog.ShowApply = false;

                        Font initialFont = null;
                        try
                        {
                            initialFont = new Font(settings.FontName, settings.FontSize, FontStyle.Regular, GraphicsUnit.Point);
                            fontDialog.Font = initialFont;
                        }
                        catch
                        {
                        }

                        if (fontDialog.ShowDialog() == DialogResult.OK)
                        {
                            settings.FontName = fontDialog.Font.FontFamily.Name;
                            settings.FontSize = (int)Math.Round(fontDialog.Font.Size);
                            btnFont.Text = settings.FontName + ", " + settings.FontSize + "pt";
                        }

                        if (initialFont != null)
                            initialFont.Dispose();
                    }
                };
                y += ctrlRow;
```

- [ ] **Step 2: Update the Controls.AddRange call**

In `NowPlayingOverlay.cs`, replace lines 158–167. Old:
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

New:
```csharp
                configPanel.Controls.AddRange(new Control[] {
                    chkEnabled,
                    lblPosition, cmbPosition,
                    lblFont, btnFont,
                    lblCoverSize, numCoverSize,
                    lblFadeIn, numFadeIn,
                    lblShow, numShow,
                    lblFadeOut, numFadeOut
                });
```

- [ ] **Step 3: Remove the old Tag actions for font controls**

In `NowPlayingOverlay.cs`, delete lines 173–176:
```csharp
                txtFont.Tag = new Action<PluginSettings>((s) =>
                    s.FontName = txtFont.Text);
                numFontSize.Tag = new Action<PluginSettings>((s) =>
                    s.FontSize = (int)numFontSize.Value);
```

No replacement needed — the button click handler writes to `settings` directly, so by the time `SaveSettings()` runs, `settings.FontName` and `settings.FontSize` are already current.

- [ ] **Step 4: Reduce ConfigurationPanelHeight**

In `NowPlayingOverlay.cs`, line 41, change:
```csharp
            about.ConfigurationPanelHeight = 700;
```
to:
```csharp
            about.ConfigurationPanelHeight = 640;
```

Two rows removed (labelRow + ctrlRow ≈ 60px at default DPI).

- [ ] **Step 5: Build and verify**

Run the build:
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\msbuild.exe" CSharpDll.sln /p:Configuration=Release /p:Platform=x86
```

Expected: Build succeeds. Expected warnings (MSB3644, MSB3270) are harmless.

- [ ] **Step 6: Commit**

```bash
git add NowPlayingOverlay.cs
git commit -m "feat: replace manual font input with system FontDialog"
```
