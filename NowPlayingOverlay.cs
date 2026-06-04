using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MusicBeePlugin
{
    public partial class Plugin
    {
        private MusicBeeApiInterface mbApiInterface;
        private PluginInfo about = new PluginInfo();
        private OverlayForm overlayForm;
        private PluginSettings settings;
        private string settingsFilePath;
        private Panel configPanel;

        public PluginInfo Initialise(IntPtr apiInterfacePtr)
        {
            mbApiInterface = new MusicBeeApiInterface();
            mbApiInterface.Initialise(apiInterfacePtr);

            string dataPath = mbApiInterface.Setting_GetPersistentStoragePath();
            string settingsDir = Path.Combine(dataPath, "mb_nowplaying_overlay");
            settingsFilePath = Path.Combine(settingsDir, "settings.xml");
            settings = PluginSettings.Load(settingsFilePath);

            overlayForm = new OverlayForm();

            about.PluginInfoVersion = PluginInfoVersion;
            about.Name = "Now Playing Overlay";
            about.Description = "Displays a transparent overlay with album art, song name, and artist when a new track plays";
            about.Author = "MusicBee Plugin Developer";
            about.TargetApplication = "";
            about.Type = PluginType.General;
            about.VersionMajor = 1;
            about.VersionMinor = 0;
            about.Revision = 0;
            about.MinInterfaceVersion = MinInterfaceVersion;
            about.MinApiRevision = MinApiRevision;
            about.ReceiveNotifications = ReceiveNotificationFlags.PlayerEvents;
            about.ConfigurationPanelHeight = 460;
            return about;
        }

        public bool Configure(IntPtr panelHandle)
        {
            if (panelHandle != IntPtr.Zero)
            {
                configPanel = (Panel)Panel.FromHandle(panelHandle);

                int panelW = configPanel.ClientSize.Width - 8;
                int y = 0;
                int spacing = 56;

                CheckBox chkEnabled = new CheckBox();
                chkEnabled.AutoSize = true;
                chkEnabled.Location = new Point(0, y + 4);
                chkEnabled.Text = "Enable overlay";
                chkEnabled.Checked = settings.Enabled;
                y += spacing;

                Label lblPosition = new Label();
                lblPosition.AutoSize = true;
                lblPosition.Location = new Point(0, y + 6);
                lblPosition.Text = "Position:";

                ComboBox cmbPosition = new ComboBox();
                cmbPosition.Bounds = new Rectangle(0, y + 24, panelW, 22);
                cmbPosition.DropDownStyle = ComboBoxStyle.DropDownList;
                cmbPosition.Items.AddRange(new object[] { "Left Center", "Right Center", "Top Center", "Bottom Center", "Center" });
                cmbPosition.SelectedIndex = (int)settings.Position;
                y += spacing;

                Label lblFont = new Label();
                lblFont.AutoSize = true;
                lblFont.Location = new Point(0, y + 6);
                lblFont.Text = "Font Name:";

                TextBox txtFont = new TextBox();
                txtFont.Bounds = new Rectangle(0, y + 24, panelW, 22);
                txtFont.Text = settings.FontName;
                y += spacing;

                Label lblFontSize = new Label();
                lblFontSize.AutoSize = true;
                lblFontSize.Location = new Point(0, y + 6);
                lblFontSize.Text = "Font Size (pt):";

                NumericUpDown numFontSize = new NumericUpDown();
                numFontSize.Bounds = new Rectangle(0, y + 24, panelW, 22);
                numFontSize.Minimum = 8;
                numFontSize.Maximum = 72;
                numFontSize.Value = settings.FontSize;
                y += spacing;

                Label lblCoverSize = new Label();
                lblCoverSize.AutoSize = true;
                lblCoverSize.Location = new Point(0, y + 6);
                lblCoverSize.Text = "Cover Size (px):";

                NumericUpDown numCoverSize = new NumericUpDown();
                numCoverSize.Bounds = new Rectangle(0, y + 24, panelW, 22);
                numCoverSize.Minimum = 50;
                numCoverSize.Maximum = 600;
                numCoverSize.Value = settings.CoverSize;
                y += spacing;

                Label lblFadeIn = new Label();
                lblFadeIn.AutoSize = true;
                lblFadeIn.Location = new Point(0, y + 6);
                lblFadeIn.Text = "Fade In (ms):";

                NumericUpDown numFadeIn = new NumericUpDown();
                numFadeIn.Bounds = new Rectangle(0, y + 24, panelW, 22);
                numFadeIn.Minimum = 0;
                numFadeIn.Maximum = 5000;
                numFadeIn.Increment = 100;
                numFadeIn.Value = settings.FadeInMs;
                y += spacing;

                Label lblShow = new Label();
                lblShow.AutoSize = true;
                lblShow.Location = new Point(0, y + 6);
                lblShow.Text = "Show Duration (ms):";

                NumericUpDown numShow = new NumericUpDown();
                numShow.Bounds = new Rectangle(0, y + 24, panelW, 22);
                numShow.Minimum = 500;
                numShow.Maximum = 30000;
                numShow.Increment = 500;
                numShow.Value = settings.ShowDurationMs;
                y += spacing;

                Label lblFadeOut = new Label();
                lblFadeOut.AutoSize = true;
                lblFadeOut.Location = new Point(0, y + 6);
                lblFadeOut.Text = "Fade Out (ms):";

                NumericUpDown numFadeOut = new NumericUpDown();
                numFadeOut.Bounds = new Rectangle(0, y + 24, panelW, 22);
                numFadeOut.Minimum = 0;
                numFadeOut.Maximum = 5000;
                numFadeOut.Increment = 100;
                numFadeOut.Value = settings.FadeOutMs;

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

                chkEnabled.Tag = new Action<PluginSettings>((s) =>
                    s.Enabled = chkEnabled.Checked);
                cmbPosition.Tag = new Action<PluginSettings>((s) =>
                    s.Position = (OverlayPosition)cmbPosition.SelectedIndex);
                txtFont.Tag = new Action<PluginSettings>((s) =>
                    s.FontName = txtFont.Text);
                numFontSize.Tag = new Action<PluginSettings>((s) =>
                    s.FontSize = (int)numFontSize.Value);
                numCoverSize.Tag = new Action<PluginSettings>((s) =>
                    s.CoverSize = (int)numCoverSize.Value);
                numFadeIn.Tag = new Action<PluginSettings>((s) =>
                    s.FadeInMs = (int)numFadeIn.Value);
                numShow.Tag = new Action<PluginSettings>((s) =>
                    s.ShowDurationMs = (int)numShow.Value);
                numFadeOut.Tag = new Action<PluginSettings>((s) =>
                    s.FadeOutMs = (int)numFadeOut.Value);
            }
            return false;
        }

        public void SaveSettings()
        {
            try
            {
                if (configPanel != null)
                {
                    foreach (Control ctrl in configPanel.Controls)
                    {
                        if (ctrl.Tag != null && ctrl.Tag is Action<PluginSettings>)
                        {
                            Action<PluginSettings> setter = (Action<PluginSettings>)ctrl.Tag;
                            setter(settings);
                        }
                    }
                }
                settings.Save(settingsFilePath);
            }
            catch (Exception)
            {
            }
        }

        public void Close(PluginCloseReason reason)
        {
            if (overlayForm != null)
            {
                overlayForm.HideOverlay();
                overlayForm.Dispose();
                overlayForm = null;
            }
        }

        public void Uninstall()
        {
            try
            {
                string dataPath = mbApiInterface.Setting_GetPersistentStoragePath();
                string settingsDir = Path.Combine(dataPath, "mb_nowplaying_overlay");
                if (Directory.Exists(settingsDir))
                {
                    Directory.Delete(settingsDir, true);
                }
            }
            catch (Exception)
            {
            }
        }

        public void ReceiveNotification(string sourceFileUrl, NotificationType type)
        {
            switch (type)
            {
                case NotificationType.PluginStartup:
                    switch (mbApiInterface.Player_GetPlayState())
                    {
                        case PlayState.Playing:
                        case PlayState.Paused:
                            ShowNowPlayingOverlay();
                            break;
                    }
                    break;
                case NotificationType.TrackChanged:
                    ShowNowPlayingOverlay();
                    break;
                case NotificationType.NowPlayingArtworkReady:
                    ShowNowPlayingOverlay();
                    break;
            }
        }

        private void ShowNowPlayingOverlay()
        {
            if (!settings.Enabled)
                return;

            Image coverArt = null;
            try
            {
                if (overlayForm == null || overlayForm.IsDisposed)
                    return;

                string title = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.TrackTitle);
                string artist = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.Artist);

                string artworkPath = mbApiInterface.NowPlaying_GetArtwork();
                if (!string.IsNullOrEmpty(artworkPath))
                {
                    if (artworkPath.StartsWith("/9j/") || artworkPath.StartsWith("iVBOR") || artworkPath.StartsWith("R0lGOD"))
                    {
                        byte[] imageBytes = Convert.FromBase64String(artworkPath);
                        using (MemoryStream ms = new MemoryStream(imageBytes))
                        {
                            coverArt = Image.FromStream(ms);
                        }
                    }
                    else if (File.Exists(artworkPath))
                    {
                        coverArt = Image.FromFile(artworkPath);
                    }
                }
                else
                {
                    artworkPath = mbApiInterface.NowPlaying_GetDownloadedArtwork();
                    if (!string.IsNullOrEmpty(artworkPath) && File.Exists(artworkPath))
                    {
                        coverArt = Image.FromFile(artworkPath);
                    }
                }

                overlayForm.ShowOverlay(coverArt, title, artist, settings);
            }
            catch (Exception ex)
            {
                mbApiInterface.MB_Trace("NowPlayingOverlay: Error showing overlay: " + ex.Message);
            }
            finally
            {
                if (coverArt != null)
                    coverArt.Dispose();
            }
        }
    }
}
