using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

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
        private const int ULW_ALPHA = 0x00000002;
        private const int AC_SRC_OVER = 0x00;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_HIDEWINDOW = 0x0080;
        private const uint SWP_NOACTIVATE = 0x0010;

        private IntPtr hwnd;
        private bool disposed;
        private Thread animThread;
        private volatile bool animRunning;
        private OverlayState state = OverlayState.Idle;
        private int currentAlpha;
        private PluginSettings settings;
        private Image coverArt;
        private string title;
        private string artist;
        private int windowX;
        private int windowY;
        private int windowW;
        private int windowH;
        private readonly object lockObj = new object();

        private IntPtr cachedScrDc;
        private IntPtr cachedMemDc;
        private IntPtr cachedHBitmap;
        private IntPtr cachedOldBmp;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [DllImport("user32.dll")]
        private static extern IntPtr CreateWindowEx(int dwExStyle, string lpClassName,
            string lpWindowName, int dwStyle, int x, int y, int nWidth, int nHeight,
            IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst,
            ref NativePoint pptDst, ref NativeSize psize, IntPtr hdcSrc, ref NativePoint pptSrc,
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
        private struct NativePoint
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
        }

        public void ShowOverlay(Image newCoverArt, string newTitle, string newArtist, PluginSettings newSettings)
        {
            lock (lockObj)
            {
                StopAnimation();

                if (coverArt != null)
                {
                    coverArt.Dispose();
                    coverArt = null;
                }
                coverArt = newCoverArt != null ? new Bitmap(newCoverArt) : null;
                title = newTitle;
                artist = newArtist;
                settings = newSettings;

                currentAlpha = 0;
                state = OverlayState.FadingIn;

                UpdateWindowSizeAndPosition();

                animRunning = true;
                animThread = new Thread(AnimationLoop);
                animThread.IsBackground = true;
                animThread.Start();
            }
        }

        public void HideOverlay()
        {
            lock (lockObj)
            {
                StopAnimation();
                state = OverlayState.Idle;

                if (coverArt != null)
                {
                    coverArt.Dispose();
                    coverArt = null;
                }
            }
        }

        public void Dispose()
        {
            lock (lockObj)
            {
                if (disposed) return;
                disposed = true;

                animRunning = false;
                if (animThread != null && animThread.IsAlive)
                {
                    animThread.Join(1000);
                }

                if (coverArt != null) coverArt.Dispose();

                ReleaseCachedGdi();

                if (hwnd != IntPtr.Zero)
                {
                    DestroyWindow(hwnd);
                    hwnd = IntPtr.Zero;
                }
            }
        }

        ~OverlayForm()
        {
            try
            {
                ReleaseCachedGdi();
            }
            catch { }
            try
            {
                if (hwnd != IntPtr.Zero)
                    DestroyWindow(hwnd);
            }
            catch { }
            try
            {
                if (coverArt != null) coverArt.Dispose();
            }
            catch { }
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

            if (windowW < 1) windowW = 1;
            if (windowH < 1) windowH = 1;

            Rectangle screen = ScreenBounds();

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

        private static Rectangle ScreenBounds()
        {
            try
            {
                return System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            }
            catch
            {
                return new Rectangle(0, 0, 1920, 1080);
            }
        }

        private void AnimationLoop()
        {
            int localElapsed = 0;

            try
            {
                CreateNativeWindow();
                if (hwnd == IntPtr.Zero)
                    return;

                SetWindowPos(hwnd, HWND_TOPMOST, windowX, windowY, windowW, windowH,
                    SWP_SHOWWINDOW | SWP_NOACTIVATE);

                RenderCachedFrame();
                if (cachedMemDc == IntPtr.Zero)
                    return;

                while (animRunning)
                {
                    Thread.Sleep(33);
                    if (!animRunning) break;
                    localElapsed += 33;

                    try
                    {
                        switch (state)
                        {
                            case OverlayState.FadingIn:
                                int fadeInMs = (settings != null && settings.FadeInMs > 0) ? settings.FadeInMs : 1;
                                currentAlpha = Math.Min(255, (int)(255.0 * localElapsed / fadeInMs));
                                if (currentAlpha >= 255)
                                {
                                    currentAlpha = 255;
                                    localElapsed = 0;
                                    state = OverlayState.Showing;
                                }
                                PresentFrame();
                                break;

                            case OverlayState.Showing:
                                if (localElapsed >= (settings != null ? settings.ShowDurationMs : 4000))
                                {
                                    localElapsed = 0;
                                    state = OverlayState.FadingOut;
                                }
                                break;

                            case OverlayState.FadingOut:
                                int fadeOutMs = (settings != null && settings.FadeOutMs > 0) ? settings.FadeOutMs : 1;
                                currentAlpha = Math.Max(0, 255 - (int)(255.0 * localElapsed / fadeOutMs));
                                if (currentAlpha <= 0)
                                {
                                    currentAlpha = 0;
                                    state = OverlayState.Idle;
                                    animRunning = false;
                                    PresentFrame();
                                }
                                else
                                {
                                    PresentFrame();
                                }
                                break;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            finally
            {
                ReleaseCachedGdi();

                if (hwnd != IntPtr.Zero)
                {
                    SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_HIDEWINDOW | SWP_NOACTIVATE);
                    DestroyWindow(hwnd);
                    hwnd = IntPtr.Zero;
                }
            }
        }

        private void RenderCachedFrame()
        {
            string displayTitle = string.IsNullOrEmpty(title) ? "Unknown Title" : title;
            string displayArtist = string.IsNullOrEmpty(artist) ? "Unknown Artist" : artist;

            using (Bitmap frame = OverlayRenderer.Render(coverArt, displayTitle, displayArtist, settings))
            {
                if (frame == null)
                    return;

                cachedScrDc = GetDC(IntPtr.Zero);
                if (cachedScrDc == IntPtr.Zero)
                    return;

                cachedMemDc = CreateCompatibleDC(cachedScrDc);
                if (cachedMemDc == IntPtr.Zero)
                {
                    ReleaseDC(IntPtr.Zero, cachedScrDc);
                    cachedScrDc = IntPtr.Zero;
                    return;
                }

                cachedHBitmap = frame.GetHbitmap(Color.FromArgb(0, 0, 0, 0));
                if (cachedHBitmap == IntPtr.Zero)
                {
                    DeleteDC(cachedMemDc);
                    ReleaseDC(IntPtr.Zero, cachedScrDc);
                    cachedMemDc = IntPtr.Zero;
                    cachedScrDc = IntPtr.Zero;
                    return;
                }

                cachedOldBmp = SelectObject(cachedMemDc, cachedHBitmap);
            }
        }

        private void PresentFrame()
        {
            if (hwnd == IntPtr.Zero || cachedMemDc == IntPtr.Zero)
                return;

            NativePoint pointSource = new NativePoint { x = 0, y = 0 };
            NativePoint topPos = new NativePoint { x = windowX, y = windowY };
            NativeSize size = new NativeSize { cx = windowW, cy = windowH };

            BLENDFUNCTION blend = new BLENDFUNCTION
            {
                BlendOp = AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = (byte)currentAlpha,
                AlphaFormat = 1
            };

            UpdateLayeredWindow(hwnd, cachedScrDc, ref topPos, ref size,
                cachedMemDc, ref pointSource, 0, ref blend, ULW_ALPHA);
        }

        private void ReleaseCachedGdi()
        {
            try
            {
                if (cachedMemDc != IntPtr.Zero && cachedOldBmp != IntPtr.Zero)
                {
                    IntPtr deselected = SelectObject(cachedMemDc, cachedOldBmp);
                    if (deselected != IntPtr.Zero && deselected != cachedOldBmp)
                        DeleteObject(deselected);
                }
            }
            catch { }

            if (cachedHBitmap != IntPtr.Zero) { DeleteObject(cachedHBitmap); cachedHBitmap = IntPtr.Zero; }
            if (cachedMemDc != IntPtr.Zero) { DeleteDC(cachedMemDc); cachedMemDc = IntPtr.Zero; }
            if (cachedScrDc != IntPtr.Zero) { ReleaseDC(IntPtr.Zero, cachedScrDc); cachedScrDc = IntPtr.Zero; }
            cachedOldBmp = IntPtr.Zero;
        }

        private void StopAnimation()
        {
            if (animRunning || (animThread != null && animThread.IsAlive))
            {
                animRunning = false;
                if (animThread != null && animThread.IsAlive)
                {
                    animThread.Join(500);
                }
                animThread = null;
            }
        }
    }
}
