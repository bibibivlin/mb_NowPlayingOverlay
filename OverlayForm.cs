using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MusicBeePlugin
{
    internal enum OverlayState
    {
        Idle,
        FadingIn,
        Showing,
        FadingOut
    }

    public class OverlayForm : Form
    {
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int GWL_EXSTYLE = -20;
        private const int ULW_ALPHA = 0x00000002;
        private const int AC_SRC_OVER = 0x00;

        private Timer animationTimer;
        private OverlayState state = OverlayState.Idle;
        private int elapsedMs;
        private int currentAlpha;
        private PluginSettings settings;
        private Image coverArt;
        private string title;
        private string artist;
        private Bitmap currentBitmap;

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst,
            ref Point pptDst, ref NativeSize psize, IntPtr hdcSrc, ref Point pptSrc,
            int crKey, [In] ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [StructLayout(LayoutKind.Sequential)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public int cx;
            public int cy;
        }

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;

            animationTimer = new Timer();
            animationTimer.Interval = 33;
            animationTimer.Tick += AnimationTimer_Tick;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public void ShowOverlay(Image newCoverArt, string newTitle, string newArtist, PluginSettings newSettings)
        {
            if (coverArt != null)
            {
                coverArt.Dispose();
                coverArt = null;
            }

            coverArt = newCoverArt != null ? new Bitmap(newCoverArt) : null;
            title = newTitle;
            artist = newArtist;
            settings = newSettings;

            elapsedMs = 0;
            currentAlpha = 0;
            state = OverlayState.Idle;

            if (currentBitmap != null)
            {
                currentBitmap.Dispose();
                currentBitmap = null;
            }

            animationTimer.Stop();
            UpdateWindowSizeAndPosition();
            state = OverlayState.FadingIn;
            animationTimer.Start();
        }

        public void HideOverlay()
        {
            animationTimer.Stop();
            state = OverlayState.Idle;
            Visible = false;

            if (coverArt != null)
            {
                coverArt.Dispose();
                coverArt = null;
            }
            if (currentBitmap != null)
            {
                currentBitmap.Dispose();
                currentBitmap = null;
            }
        }

        private void UpdateWindowSizeAndPosition()
        {
            Bitmap temp = OverlayRenderer.Render(coverArt, title, artist, settings);
            Size = new System.Drawing.Size(temp.Width, temp.Height);
            temp.Dispose();

            Rectangle screen = Screen.PrimaryScreen.Bounds;
            int x = 0;
            int y = 0;

            switch (settings.Position)
            {
                case OverlayPosition.LeftCenter:
                    x = 20;
                    y = (screen.Height - Size.Height) / 2;
                    break;
                case OverlayPosition.RightCenter:
                    x = screen.Width - Size.Width - 20;
                    y = (screen.Height - Size.Height) / 2;
                    break;
                case OverlayPosition.TopCenter:
                    x = (screen.Width - Size.Width) / 2;
                    y = 20;
                    break;
                case OverlayPosition.BottomCenter:
                    x = (screen.Width - Size.Width) / 2;
                    y = screen.Height - Size.Height - 20;
                    break;
                case OverlayPosition.Center:
                    x = (screen.Width - Size.Width) / 2;
                    y = (screen.Height - Size.Height) / 2;
                    break;
            }

            Location = new System.Drawing.Point(x, y);
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            int tickMs = 33;
            elapsedMs += tickMs;

            switch (state)
            {
                case OverlayState.FadingIn:
                    int fadeInTotal = settings.FadeInMs > 0 ? settings.FadeInMs : 1;
                    currentAlpha = Math.Min(255, (int)(255.0 * elapsedMs / fadeInTotal));
                    if (currentAlpha >= 255)
                    {
                        currentAlpha = 255;
                        elapsedMs = 0;
                        state = OverlayState.Showing;
                    }
                    RenderFrame();
                    break;

                case OverlayState.Showing:
                    if (elapsedMs >= settings.ShowDurationMs)
                    {
                        elapsedMs = 0;
                        state = OverlayState.FadingOut;
                    }
                    if (!Visible)
                    {
                        Visible = true;
                        RenderFrame();
                    }
                    break;

                case OverlayState.FadingOut:
                    int fadeOutTotal = settings.FadeOutMs > 0 ? settings.FadeOutMs : 1;
                    currentAlpha = Math.Max(0, 255 - (int)(255.0 * elapsedMs / fadeOutTotal));
                    if (currentAlpha <= 0)
                    {
                        currentAlpha = 0;
                        state = OverlayState.Idle;
                        animationTimer.Stop();
                        Visible = false;
                    }
                    RenderFrame();
                    break;
            }
        }

        private void RenderFrame()
        {
            if (currentBitmap != null)
            {
                currentBitmap.Dispose();
                currentBitmap = null;
            }

            string displayTitle = string.IsNullOrEmpty(title) ? "Unknown Title" : title;
            string displayArtist = string.IsNullOrEmpty(artist) ? "Unknown Artist" : artist;

            currentBitmap = OverlayRenderer.Render(coverArt, displayTitle, displayArtist, settings);

            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                hBitmap = currentBitmap.GetHbitmap(Color.FromArgb(0, 0, 0, 0));
                oldBitmap = SelectObject(memDc, hBitmap);

                Point pointSource = new Point { x = 0, y = 0 };
                Point topPos = new Point { x = Location.X, y = Location.Y };
                NativeSize size = new NativeSize { cx = currentBitmap.Width, cy = currentBitmap.Height };

                BLENDFUNCTION blend = new BLENDFUNCTION
                {
                    BlendOp = AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = (byte)currentAlpha,
                    AlphaFormat = 1
                };

                UpdateLayeredWindow(Handle, screenDc, ref topPos, ref size,
                    memDc, ref pointSource, 0, ref blend, ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero)
                {
                    IntPtr deselected = SelectObject(memDc, oldBitmap);
                    if (deselected != IntPtr.Zero && deselected != oldBitmap)
                    {
                        DeleteObject(deselected);
                    }
                }
                ReleaseDC(IntPtr.Zero, screenDc);
                DeleteDC(memDc);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animationTimer.Stop();
                animationTimer.Dispose();
                if (coverArt != null) coverArt.Dispose();
                if (currentBitmap != null) currentBitmap.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
