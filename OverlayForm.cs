using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Timers;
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

    public class OverlayForm : IDisposable
    {
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_POPUP = unchecked((int)0x80000000);
        private const int WS_VISIBLE = 0x10000000;
        private const int ULW_ALPHA = 0x00000002;
        private const int AC_SRC_OVER = 0x00;

        private IntPtr hwnd;
        private bool disposed;
        private System.Timers.Timer animationTimer;
        private OverlayState state = OverlayState.Idle;
        private int elapsedMs;
        private int currentAlpha;
        private PluginSettings settings;
        private Image coverArt;
        private string title;
        private string artist;
        private Bitmap currentBitmap;
        private int windowX;
        private int windowY;
        private int windowW;
        private int windowH;
        private readonly object lockObj = new object();

        [DllImport("user32.dll")]
        private static extern IntPtr CreateWindowEx(int dwExStyle, string lpClassName,
            string lpWindowName, int dwStyle, int x, int y, int nWidth, int nHeight,
            IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst,
            ref Point pptDst, ref NativeSize psize, IntPtr hdcSrc, ref Point pptSrc,
            int crKey, [In] ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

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

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        public OverlayForm()
        {
            animationTimer = new System.Timers.Timer();
            animationTimer.Interval = 33;
            animationTimer.AutoReset = true;
            animationTimer.Elapsed += AnimationTimer_Elapsed;
        }

        public void ShowOverlay(Image newCoverArt, string newTitle, string newArtist, PluginSettings newSettings)
        {
            lock (lockObj)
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

                if (hwnd == IntPtr.Zero)
                {
                    CreateNativeWindow();
                }

                UpdateWindowSizeAndPosition();
                SetWindowPos(hwnd, HWND_TOPMOST, windowX, windowY, windowW, windowH, 0x0040);
                state = OverlayState.FadingIn;
                animationTimer.Start();
            }
        }

        public void HideOverlay()
        {
            lock (lockObj)
            {
                animationTimer.Stop();
                state = OverlayState.Idle;

                if (hwnd != IntPtr.Zero)
                {
                    SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0080);
                }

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
        }

        public void Dispose()
        {
            lock (lockObj)
            {
                disposed = true;
                animationTimer.Stop();
                animationTimer.Dispose();
                if (coverArt != null) coverArt.Dispose();
                if (currentBitmap != null) currentBitmap.Dispose();
                if (hwnd != IntPtr.Zero)
                {
                    DestroyWindow(hwnd);
                    hwnd = IntPtr.Zero;
                }
            }
        }

        public bool IsDisposed
        {
            get { return disposed; }
        }

        private void CreateNativeWindow()
        {
            IntPtr hInstance = GetModuleHandle(null);
            int exStyle = WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE;
            int style = WS_POPUP;

            hwnd = CreateWindowEx(exStyle, "STATIC", "", style,
                0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
        }

        private void UpdateWindowSizeAndPosition()
        {
            Bitmap temp = OverlayRenderer.Render(coverArt, title, artist, settings);
            windowW = temp.Width;
            windowH = temp.Height;
            temp.Dispose();

            Rectangle screen = Screen.PrimaryScreen.Bounds;

            switch (settings.Position)
            {
                case OverlayPosition.LeftCenter:
                    windowX = 20;
                    windowY = (screen.Height - windowH) / 2;
                    break;
                case OverlayPosition.RightCenter:
                    windowX = screen.Width - windowW - 20;
                    windowY = (screen.Height - windowH) / 2;
                    break;
                case OverlayPosition.TopCenter:
                    windowX = (screen.Width - windowW) / 2;
                    windowY = 20;
                    break;
                case OverlayPosition.BottomCenter:
                    windowX = (screen.Width - windowW) / 2;
                    windowY = screen.Height - windowH - 20;
                    break;
                case OverlayPosition.Center:
                    windowX = (screen.Width - windowW) / 2;
                    windowY = (screen.Height - windowH) / 2;
                    break;
            }
        }

        private void AnimationTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            lock (lockObj)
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
                        break;

                    case OverlayState.FadingOut:
                        int fadeOutTotal = settings.FadeOutMs > 0 ? settings.FadeOutMs : 1;
                        currentAlpha = Math.Max(0, 255 - (int)(255.0 * elapsedMs / fadeOutTotal));
                        if (currentAlpha <= 0)
                        {
                            currentAlpha = 0;
                            state = OverlayState.Idle;
                            animationTimer.Stop();
                            if (hwnd != IntPtr.Zero)
                            {
                                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0080);
                            }
                        }
                        RenderFrame();
                        break;
                }
            }
        }

        private void RenderFrame()
        {
            if (hwnd == IntPtr.Zero)
                return;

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
                Point topPos = new Point { x = windowX, y = windowY };
                NativeSize size = new NativeSize { cx = currentBitmap.Width, cy = currentBitmap.Height };

                BLENDFUNCTION blend = new BLENDFUNCTION
                {
                    BlendOp = AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = (byte)currentAlpha,
                    AlphaFormat = 1
                };

                UpdateLayeredWindow(hwnd, screenDc, ref topPos, ref size,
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
    }
}
