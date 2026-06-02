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
            about.ConfigurationPanelHeight = 180;
            return about;
        }

        public bool Configure(IntPtr panelHandle)
        {
            if (panelHandle != IntPtr.Zero)
            {
                configPanel = (Panel)Panel.FromHandle(panelHandle);

                int y = 0;
                int rowHeight = 28;
                int labelWidth = 80;
                int controlX = labelWidth + 10;

                Label lblPosition = new Label();
                lblPosition.AutoSize = true;
                lblPosition.Location = new Point(0, y + 4);
                lblPosition.Text = "Position:";

                ComboBox cmbPosition = new ComboBox();
                cmbPosition.Bounds = new Rectangle(controlX, y, 140, cmbPosition.Height);
                cmbPosition.DropDownStyle = ComboBoxStyle.DropDownList;
                cmbPosition.Items.AddRange(new object[] { "Left Center", "Right Center", "Top Center", "Bottom Center", "Center" });
                cmbPosition.SelectedIndex = (int)settings.Position;

                y += rowHeight;

                Label lblFont = new Label();
                lblFont.AutoSize = true;
                lblFont.Location = new Point(0, y + 4);
                lblFont.Text = "Font:";

                TextBox txtFont = new TextBox();
                txtFont.Bounds = new Rectangle(controlX, y, 140, txtFont.Height);
                txtFont.Text = settings.FontName;

                Label lblFontSize = new Label();
                lblFontSize.AutoSize = true;
                lblFontSize.Location = new Point(controlX + 150, y + 4);
                lblFontSize.Text = "Size:";

                NumericUpDown numFontSize = new NumericUpDown();
                numFontSize.Bounds = new Rectangle(controlX + 190, y, 55, numFontSize.Height);
                numFontSize.Minimum = 8;
                numFontSize.Maximum = 72;
                numFontSize.Value = settings.FontSize;

                y += rowHeight;

                Label lblCoverSize = new Label();
                lblCoverSize.AutoSize = true;
                lblCoverSize.Location = new Point(0, y + 4);
                lblCoverSize.Text = "Cover Size:";

                NumericUpDown numCoverSize = new NumericUpDown();
                numCoverSize.Bounds = new Rectangle(controlX, y, 70, numCoverSize.Height);
                numCoverSize.Minimum = 50;
                numCoverSize.Maximum = 600;
                numCoverSize.Value = settings.CoverSize;

                y += rowHeight;

                Label lblFadeIn = new Label();
                lblFadeIn.AutoSize = true;
                lblFadeIn.Location = new Point(0, y + 4);
                lblFadeIn.Text = "Fade In:";

                NumericUpDown numFadeIn = new NumericUpDown();
                numFadeIn.Bounds = new Rectangle(controlX, y, 65, numFadeIn.Height);
                numFadeIn.Minimum = 0;
                numFadeIn.Maximum = 5000;
                numFadeIn.Increment = 100;
                numFadeIn.Value = settings.FadeInMs;

                Label lblFadeInUnit = new Label();
                lblFadeInUnit.AutoSize = true;
                lblFadeInUnit.Location = new Point(controlX + 70, y + 4);
                lblFadeInUnit.Text = "ms";

                Label lblShow = new Label();
                lblShow.AutoSize = true;
                lblShow.Location = new Point(controlX + 100, y + 4);
                lblShow.Text = "Show:";

                NumericUpDown numShow = new NumericUpDown();
                numShow.Bounds = new Rectangle(controlX + 145, y, 65, numShow.Height);
                numShow.Minimum = 500;
                numShow.Maximum = 30000;
                numShow.Increment = 500;
                numShow.Value = settings.ShowDurationMs;

                Label lblShowUnit = new Label();
                lblShowUnit.AutoSize = true;
                lblShowUnit.Location = new Point(controlX + 215, y + 4);
                lblShowUnit.Text = "ms";

                Label lblFadeOut = new Label();
                lblFadeOut.AutoSize = true;
                lblFadeOut.Location = new Point(controlX + 245, y + 4);
                lblFadeOut.Text = "Fade Out:";

                NumericUpDown numFadeOut = new NumericUpDown();
                numFadeOut.Bounds = new Rectangle(controlX + 310, y, 65, numFadeOut.Height);
                numFadeOut.Minimum = 0;
                numFadeOut.Maximum = 5000;
                numFadeOut.Increment = 100;
                numFadeOut.Value = settings.FadeOutMs;

                Label lblFadeOutUnit = new Label();
                lblFadeOutUnit.AutoSize = true;
                lblFadeOutUnit.Location = new Point(controlX + 380, y + 4);
                lblFadeOutUnit.Text = "ms";

                configPanel.Controls.AddRange(new Control[] {
                    lblPosition, cmbPosition,
                    lblFont, txtFont, lblFontSize, numFontSize,
                    lblCoverSize, numCoverSize,
                    lblFadeIn, numFadeIn, lblFadeInUnit,
                    lblShow, numShow, lblShowUnit,
                    lblFadeOut, numFadeOut, lblFadeOutUnit
                });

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
            }
        }

        private void ShowNowPlayingOverlay()
        {
            Image coverArt = null;
            try
            {
                if (overlayForm == null || overlayForm.IsDisposed)
                    return;

                string title = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.TrackTitle);
                string artist = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.Artist);

                string artworkPath = mbApiInterface.NowPlaying_GetDownloadedArtwork();
                if (!string.IsNullOrEmpty(artworkPath) && File.Exists(artworkPath))
                {
                    coverArt = Image.FromFile(artworkPath);
                }

                overlayForm.ShowOverlay(coverArt, title, artist, settings);
            }
            catch (Exception)
            {
                mbApiInterface.MB_Trace("NowPlayingOverlay: Error showing overlay");
            }
            finally
            {
                if (coverArt != null)
                    coverArt.Dispose();
            }
        }
    }
}
