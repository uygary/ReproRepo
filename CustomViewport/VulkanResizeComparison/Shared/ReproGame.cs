using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace VulkanResizeComparison;

internal enum TestPhase
{
    None,
    Startup,
    ApplyChanges,
    ResizeStorm
}

public class ReproGame : Game
{
    private readonly string _label;
    private readonly string _windowTitle;
    private readonly bool _autoTest;
    private readonly TestPhase _phase;
    private readonly GraphicsDeviceManager _graphics;

    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;

    private int _updateCount;
    private int _drawCount;
    private int _clientSizeChangedCount;
    private bool _spaceWasDown;
    private bool _toggledSize;
    private bool _skipNextPresent;

    private bool _stormStarted;
    private Task<bool> _stormTask;
    private int _stormDoneAtDrawCount = -1;

    public int ExitCode { get; private set; }

    internal ReproGame(string label, bool autoTest, TestPhase phase)
    {
        _label = label;
        _autoTest = autoTest;
        _phase = phase;
        _windowTitle = $"VulkanResizeComparison [{label}] (pid:{Environment.ProcessId})";

        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth = 1000;
        _graphics.PreferredBackBufferHeight = 700;
        _graphics.ApplyChanges();

        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = _windowTitle;
        Window.ClientSizeChanged += OnClientSizeChanged;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        _updateCount++;

        if (!_autoTest)
        {
            KeyboardState kb = Keyboard.GetState();
            if (kb.IsKeyDown(Keys.Escape))
            {
                Exit();
            }

            bool spaceDown = kb.IsKeyDown(Keys.Space);
            if (spaceDown && !_spaceWasDown)
            {
                _toggledSize = !_toggledSize;
                if (_toggledSize)
                {
                    _graphics.PreferredBackBufferWidth = 1120;
                    _graphics.PreferredBackBufferHeight = 740;
                }
                else
                {
                    _graphics.PreferredBackBufferWidth = 1000;
                    _graphics.PreferredBackBufferHeight = 700;
                }

                _graphics.ApplyChanges();
                LogState("Space -> ApplyChanges");
            }

            _spaceWasDown = spaceDown;
            base.Update(gameTime);
            return;
        }

        if (_phase == TestPhase.ApplyChanges || _phase == TestPhase.ResizeStorm)
        {
            if (_updateCount == 5)
            {
                _graphics.PreferredBackBufferWidth = 1120;
                _graphics.PreferredBackBufferHeight = 740;
                _graphics.ApplyChanges();
                LogState($"{_phase} ApplyChanges(1120x740)");
            }
        }

        if (_phase == TestPhase.ResizeStorm)
        {
            if (!_stormStarted && _updateCount >= 8)
            {
                _stormStarted = true;
                _stormTask = Task.Run(() => X11ResizeHelper.RunResizeStorm(_label, _windowTitle));
            }
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        _drawCount++;

        Viewport vp = GraphicsDevice.Viewport;
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque);

        const int cellSize = 100;
        for (int y = 0; y < vp.Height; y += cellSize)
        {
            for (int x = 0; x < vp.Width; x += cellSize)
            {
                bool even = ((x / cellSize) + (y / cellSize)) % 2 == 0;
                Color tileColor = even ? new Color(45, 85, 145) : new Color(75, 125, 195);
                int w = Math.Min(cellSize, vp.Width - x);
                int h = Math.Min(cellSize, vp.Height - y);
                _spriteBatch.Draw(_pixel, new Rectangle(x, y, w, h), tileColor);
            }
        }

        const int border = 4;
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, vp.Width, border), Color.White);
        _spriteBatch.Draw(_pixel, new Rectangle(0, Math.Max(0, vp.Height - border), vp.Width, border), Color.White);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, border, vp.Height), Color.White);
        _spriteBatch.Draw(_pixel, new Rectangle(Math.Max(0, vp.Width - border), 0, border, vp.Height), Color.White);

        _spriteBatch.Draw(_pixel, new Rectangle(10, 10, 40, 40), Color.Red);
        _spriteBatch.Draw(_pixel, new Rectangle(Math.Max(0, vp.Width - 50), 10, 40, 40), Color.Yellow);
        _spriteBatch.Draw(_pixel, new Rectangle(10, Math.Max(0, vp.Height - 50), 40, 40), Color.Cyan);
        _spriteBatch.Draw(_pixel, new Rectangle(Math.Max(0, vp.Width - 50), Math.Max(0, vp.Height - 50), 40, 40), Color.Lime);

        _spriteBatch.End();

        if (_autoTest)
        {
            EvaluateAutoTestFrame();
        }

        base.Draw(gameTime);
    }

    protected override void EndDraw()
    {
        if (_skipNextPresent)
        {
            _skipNextPresent = false;
            return;
        }

        base.EndDraw();
    }

    private void EvaluateAutoTestFrame()
    {
        if (_phase == TestPhase.Startup && _drawCount == 3)
        {
            bool ok = VerifyBackBuffer("Phase 1 (Startup #9629)", expectedWidth: 1000, expectedHeight: 700, expectedPreferredWidth: 1000, expectedPreferredHeight: 700, requireResizeEvent: false);
            ExitCode = ok ? 0 : 1;
            _skipNextPresent = true;
            Exit();
            return;
        }

        if (_phase == TestPhase.ApplyChanges && _updateCount >= 5 && _drawCount >= 8)
        {
            bool ok = VerifyBackBuffer("Phase 2 (Runtime ApplyChanges #9629)", expectedWidth: 1120, expectedHeight: 740, expectedPreferredWidth: 1120, expectedPreferredHeight: 740, requireResizeEvent: false);
            ExitCode = ok ? 0 : 1;
            _skipNextPresent = true;
            Exit();
            return;
        }

        if (_phase == TestPhase.ResizeStorm && _stormTask != null && _stormTask.IsCompleted)
        {
            if (_stormDoneAtDrawCount < 0)
            {
                _stormDoneAtDrawCount = _drawCount;
            }

            if (_drawCount - _stormDoneAtDrawCount >= 20)
            {
                bool stormExecuted = false;
                try
                {
                    stormExecuted = _stormTask.GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[{_label}] [FAIL] Phase 3 (ResizeStorm): X11 helper threw: {ex.Message}");
                    ExitCode = 1;
                    _skipNextPresent = true;
                    Exit();
                    return;
                }

                if (!stormExecuted)
                {
                    Console.WriteLine($"[{_label}] [FAIL] Phase 3 (ResizeStorm): Could not locate X11 window.");
                    ExitCode = 1;
                    _skipNextPresent = true;
                    Exit();
                    return;
                }

                Rectangle bounds = Window.ClientBounds;
                bool ok = VerifyBackBuffer("Phase 3 (ResizeStorm #9607/#9517)", expectedWidth: bounds.Width, expectedHeight: bounds.Height, expectedPreferredWidth: 1120, expectedPreferredHeight: 740, requireResizeEvent: true);
                if (ok && (bounds.Width != 1080 || bounds.Height != 720))
                {
                    Console.WriteLine($"[{_label}] [INFO] Settled X11 ClientBounds={bounds.Width}x{bounds.Height} (storm target was 1080x720; WM may have adjusted/clamped).");
                }

                ExitCode = ok ? 0 : 1;
                _skipNextPresent = true;
                Exit();
            }
        }
    }

    private bool VerifyBackBuffer(
        string phaseName,
        int expectedWidth,
        int expectedHeight,
        int expectedPreferredWidth,
        int expectedPreferredHeight,
        bool requireResizeEvent)
    {
        PresentationParameters pp = GraphicsDevice.PresentationParameters;
        Viewport vp = GraphicsDevice.Viewport;
        Rectangle scissor = GraphicsDevice.ScissorRectangle;
        Rectangle bounds = Window.ClientBounds;

        Console.WriteLine(
            $"[{_label}] {phaseName} state: ClientBounds={bounds.Width}x{bounds.Height}, " +
            $"BackBuffer={pp.BackBufferWidth}x{pp.BackBufferHeight}, Viewport={vp.Width}x{vp.Height}, " +
            $"Scissor={scissor.Width}x{scissor.Height}, Preferred={_graphics.PreferredBackBufferWidth}x{_graphics.PreferredBackBufferHeight}, " +
            $"ClientSizeChangedCount={_clientSizeChangedCount}");
        Console.Out.Flush();

        if (expectedWidth <= 0 || expectedHeight <= 0)
        {
            Console.WriteLine($"[{_label}] [FAIL] {phaseName}: Invalid expected bounds {expectedWidth}x{expectedHeight}.");
            return false;
        }

        if (bounds.Width != expectedWidth || bounds.Height != expectedHeight)
        {
            Console.WriteLine($"[{_label}] [FAIL] {phaseName}: ClientBounds mismatch (expected {expectedWidth}x{expectedHeight}, got {bounds.Width}x{bounds.Height}).");
            return false;
        }

        if (pp.BackBufferWidth != expectedWidth || pp.BackBufferHeight != expectedHeight)
        {
            Console.WriteLine($"[{_label}] [FAIL] {phaseName}: BackBuffer mismatch (expected {expectedWidth}x{expectedHeight}, got {pp.BackBufferWidth}x{pp.BackBufferHeight}).");
            return false;
        }

        if (vp.Width != expectedWidth || vp.Height != expectedHeight)
        {
            Console.WriteLine($"[{_label}] [FAIL] {phaseName}: Viewport mismatch (expected {expectedWidth}x{expectedHeight}, got {vp.Width}x{vp.Height}).");
            return false;
        }

        if (_graphics.PreferredBackBufferWidth != expectedPreferredWidth || _graphics.PreferredBackBufferHeight != expectedPreferredHeight)
        {
            Console.WriteLine($"[{_label}] [FAIL] {phaseName}: PreferredBackBuffer mutated unexpectedly (expected {expectedPreferredWidth}x{expectedPreferredHeight}, got {_graphics.PreferredBackBufferWidth}x{_graphics.PreferredBackBufferHeight}).");
            return false;
        }

        if (requireResizeEvent && _clientSizeChangedCount < 1)
        {
            Console.WriteLine($"[{_label}] [FAIL] {phaseName}: ClientSizeChanged did not fire during X11 resize storm.");
            return false;
        }

        Color[] pixels = new Color[pp.BackBufferWidth * pp.BackBufferHeight];
        try
        {
            GraphicsDevice.GetBackBufferData(pixels);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{_label}] [FAIL] {phaseName}: GetBackBufferData threw {ex.GetType().Name}: {ex.Message}");
            return false;
        }

        int topLeftIdx = 25 * pp.BackBufferWidth + 25;
        int bottomRightX = pp.BackBufferWidth - 25;
        int bottomRightY = pp.BackBufferHeight - 25;
        int bottomRightIdx = bottomRightY * pp.BackBufferWidth + bottomRightX;

        Color topLeft = pixels[topLeftIdx];
        Color bottomRight = pixels[bottomRightIdx];

        if (!IsApproxColor(topLeft, Color.Red) || !IsApproxColor(bottomRight, Color.Lime))
        {
            Console.WriteLine(
                $"[{_label}] [FAIL] {phaseName}: Pixel check failed (crop/stretch/desync). " +
                $"TopLeft(25,25)={topLeft} (expected Red), BottomRight({bottomRightX},{bottomRightY})={bottomRight} (expected Lime).");
            return false;
        }

        Console.WriteLine($"[{_label}] [PASS] {phaseName}: Full {expectedWidth}x{expectedHeight} rendered cleanly (TopLeft={topLeft}, BottomRight={bottomRight}).");
        return true;
    }

    private static bool IsApproxColor(Color actual, Color expected)
    {
        return Math.Abs(actual.R - expected.R) <= 4
            && Math.Abs(actual.G - expected.G) <= 4
            && Math.Abs(actual.B - expected.B) <= 4;
    }

    private void OnClientSizeChanged(object sender, EventArgs e)
    {
        _clientSizeChangedCount++;
        LogState($"ClientSizeChanged #{_clientSizeChangedCount}");
    }

    private void LogState(string tag)
    {
        PresentationParameters pp = GraphicsDevice.PresentationParameters;
        Viewport vp = GraphicsDevice.Viewport;
        Rectangle bounds = Window.ClientBounds;
        Console.WriteLine(
            $"[{_label}] {tag}: ClientBounds={bounds.Width}x{bounds.Height}, " +
            $"BackBuffer={pp.BackBufferWidth}x{pp.BackBufferHeight}, Viewport={vp.Width}x{vp.Height}, " +
            $"Preferred={_graphics.PreferredBackBufferWidth}x{_graphics.PreferredBackBufferHeight}");
        Console.Out.Flush();
    }

    private static class X11ResizeHelper
    {
        private delegate int XErrorHandlerDelegate(IntPtr display, IntPtr errorEvent);

        private static readonly XErrorHandlerDelegate IgnoreErrorHandler = (_, _) => 0;

        [DllImport("libX11.so.6")]
        private static extern IntPtr XOpenDisplay(IntPtr displayName);

        [DllImport("libX11.so.6")]
        private static extern int XCloseDisplay(IntPtr display);

        [DllImport("libX11.so.6")]
        private static extern IntPtr XDefaultRootWindow(IntPtr display);

        [DllImport("libX11.so.6")]
        private static extern int XQueryTree(
            IntPtr display,
            IntPtr w,
            out IntPtr rootReturn,
            out IntPtr parentReturn,
            out IntPtr childrenReturn,
            out uint nChildrenReturn);

        [DllImport("libX11.so.6")]
        private static extern int XFree(IntPtr data);

        [DllImport("libX11.so.6")]
        private static extern int XFetchName(IntPtr display, IntPtr w, out IntPtr windowNameReturn);

        [DllImport("libX11.so.6")]
        private static extern IntPtr XInternAtom(
            IntPtr display,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string atomName,
            bool onlyIfExists);

        [DllImport("libX11.so.6")]
        private static extern int XGetWindowProperty(
            IntPtr display,
            IntPtr w,
            IntPtr property,
            nint longOffset,
            nint longLength,
            bool delete,
            IntPtr reqType,
            out IntPtr actualTypeReturn,
            out int actualFormatReturn,
            out nuint nItemsReturn,
            out nuint bytesAfterReturn,
            out IntPtr propReturn);

        [DllImport("libX11.so.6")]
        private static extern int XResizeWindow(IntPtr display, IntPtr w, uint width, uint height);

        [DllImport("libX11.so.6")]
        private static extern int XFlush(IntPtr display);

        [DllImport("libX11.so.6")]
        private static extern IntPtr XSetErrorHandler(XErrorHandlerDelegate handler);

        public static bool RunResizeStorm(string label, string windowTitle)
        {
            XSetErrorHandler(IgnoreErrorHandler);
            IntPtr display = XOpenDisplay(IntPtr.Zero);
            if (display == IntPtr.Zero)
            {
                Console.WriteLine($"[{label}] XOpenDisplay returned null.");
                return false;
            }

            try
            {
                IntPtr root = XDefaultRootWindow(display);
                IntPtr netWmNameAtom = XInternAtom(display, "_NET_WM_NAME", false);
                IntPtr utf8StringAtom = XInternAtom(display, "UTF8_STRING", false);
                IntPtr targetWindow = IntPtr.Zero;

                for (int attempt = 0; attempt < 30; attempt++)
                {
                    targetWindow = FindWindowByTitle(display, root, netWmNameAtom, utf8StringAtom, windowTitle, 0);
                    if (targetWindow != IntPtr.Zero)
                    {
                        break;
                    }

                    Thread.Sleep(50);
                }

                if (targetWindow == IntPtr.Zero)
                {
                    return false;
                }

                Console.WriteLine($"[{label}] Phase 3 found X11 window 0x{targetWindow.ToInt64():X} for '{windowTitle}'. Starting 25-step resize storm...");
                Console.Out.Flush();

                (uint Width, uint Height)[] sizes =
                {
                    (640, 420), (1180, 780), (720, 480), (1140, 750), (680, 450),
                    (1160, 760), (760, 510), (1100, 730), (650, 430), (1170, 770),
                    (820, 540), (1050, 690), (700, 460), (1150, 755), (880, 590),
                    (1180, 780), (660, 440), (1020, 680), (910, 610), (1130, 745),
                    (740, 500), (1160, 765), (860, 580), (980, 650), (1080, 720)
                };

                foreach ((uint width, uint height) in sizes)
                {
                    XResizeWindow(display, targetWindow, width, height);
                    XFlush(display);
                    Thread.Sleep(10);
                }

                Console.WriteLine($"[{label}] Phase 3 finished 25-step XResizeWindow storm (final target 1080x720).");
                Console.Out.Flush();
                return true;
            }
            finally
            {
                XCloseDisplay(display);
            }
        }

        private static IntPtr FindWindowByTitle(
            IntPtr display,
            IntPtr window,
            IntPtr netWmNameAtom,
            IntPtr utf8StringAtom,
            string targetTitle,
            int depth)
        {
            if (depth > 8)
            {
                return IntPtr.Zero;
            }

            if (MatchesTitle(display, window, netWmNameAtom, utf8StringAtom, targetTitle))
            {
                return window;
            }

            if (XQueryTree(display, window, out _, out _, out IntPtr childrenPtr, out uint childCount) == 0)
            {
                return IntPtr.Zero;
            }

            if (childrenPtr == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            try
            {
                int ptrSize = IntPtr.Size;
                for (uint i = 0; i < childCount; i++)
                {
                    IntPtr child = Marshal.ReadIntPtr(childrenPtr, (int)i * ptrSize);
                    IntPtr found = FindWindowByTitle(display, child, netWmNameAtom, utf8StringAtom, targetTitle, depth + 1);
                    if (found != IntPtr.Zero)
                    {
                        return found;
                    }
                }
            }
            finally
            {
                XFree(childrenPtr);
            }

            return IntPtr.Zero;
        }

        private static bool MatchesTitle(
            IntPtr display,
            IntPtr window,
            IntPtr netWmNameAtom,
            IntPtr utf8StringAtom,
            string targetTitle)
        {
            if (netWmNameAtom != IntPtr.Zero)
            {
                int status = XGetWindowProperty(
                    display,
                    window,
                    netWmNameAtom,
                    0,
                    256,
                    false,
                    utf8StringAtom,
                    out IntPtr actualType,
                    out int actualFormat,
                    out nuint nItems,
                    out _,
                    out IntPtr propPtr);

                if (status == 0 && propPtr != IntPtr.Zero)
                {
                    try
                    {
                        if (actualFormat == 8 && nItems > 0 && actualType != IntPtr.Zero)
                        {
                            string name = Marshal.PtrToStringUTF8(propPtr, (int)nItems);
                            if (string.Equals(name, targetTitle, StringComparison.Ordinal))
                            {
                                return true;
                            }
                        }
                    }
                    finally
                    {
                        XFree(propPtr);
                    }
                }
            }

            if (XFetchName(display, window, out IntPtr legacyNamePtr) != 0 && legacyNamePtr != IntPtr.Zero)
            {
                try
                {
                    string legacyName = Marshal.PtrToStringUTF8(legacyNamePtr);
                    if (string.Equals(legacyName, targetTitle, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
                finally
                {
                    XFree(legacyNamePtr);
                }
            }

            return false;
        }
    }
}
