using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace SnakeWallpaper;

public sealed class Form1 : Form
{
    private readonly AppSettings _settings;
    private readonly SnakeGame _game;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _trayMenu;
    private readonly KeyboardHook _keyboardHook;
    private readonly Random _random = new();
    private readonly SaveData _saveData;
    private readonly Icon _appIcon;

    private bool _isPaused;
    private bool _manualMode;
    private int _currentFps;
    private bool _toggleShortcutHeld;
    private bool _pauseShortcutHeld;
    private bool _exitShortcutHeld;
    private bool _isShuttingDown;

    public Form1()
    {
        _settings = SettingsStore.Load();

        var allBounds = Screen.AllScreens.Select(s => s.Bounds).ToArray();
        int minX = allBounds.Min(b => b.X);
        int minY = allBounds.Min(b => b.Y);
        int maxX = allBounds.Max(b => b.Right);
        int maxY = allBounds.Max(b => b.Bottom);
        int gridWidth = (maxX - minX) / _settings.CellSize;
        int gridHeight = (maxY - minY) / _settings.CellSize;

        _game = new SnakeGame(_settings, _random, gridWidth, gridHeight);
        _saveData = SaveStore.Load();
        _appIcon = IconProvider.LoadAppIcon();
        _currentFps = Math.Max(1, _settings.Fps);

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        BackColor = _settings.BackgroundColor;

        _trayMenu = BuildTrayMenu();
        _notifyIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Visible = true,
            Text = "Snake Wallpaper",
            ContextMenuStrip = _trayMenu
        };

        _timer = new System.Windows.Forms.Timer { Interval = FpsToInterval(_currentFps) };
        _timer.Tick += (_, _) => TickGame();

        _keyboardHook = new KeyboardHook();
        _keyboardHook.KeyDown += OnGlobalKeyDown;
        _keyboardHook.KeyUp += OnGlobalKeyUp;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
            return cp;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        DesktopWallpaperHost.AttachToDesktop(Handle);

        var allBounds = Screen.AllScreens.Select(s => s.Bounds).ToArray();
        int minX = allBounds.Min(b => b.X);
        int minY = allBounds.Min(b => b.Y);
        int maxX = allBounds.Max(b => b.Right);
        int maxY = allBounds.Max(b => b.Bottom);
        Bounds = new Rectangle(minX, minY, maxX - minX, maxY - minY);

        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.None;
        g.Clear(_settings.BackgroundColor);

        DrawGrid(g);
        DrawFood(g);
        DrawSnake(g);
        DrawStatus(g);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _keyboardHook.Dispose();
            _timer.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _trayMenu.Dispose();
            _appIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_isShuttingDown)
        {
            _isShuttingDown = true;
            _timer.Stop();
            DesktopWallpaperHost.DetachFromDesktop(Handle);
            DesktopWallpaperHost.RefreshDesktop();
        }

        base.OnFormClosing(e);
    }

    private void TickGame()
    {
        if (_isPaused)
        {
            return;
        }

        if (_settings.PauseWhenFullscreenApp && ForegroundWindowDetector.IsForegroundFullscreen(Handle))
        {
            return;
        }

        GameStepResult result = _game.Step(_manualMode);
        if (result == GameStepResult.AteFood)
        {
            UpdateSpeed();
            if (_game.Score > _saveData.HighScore)
            {
                _saveData.HighScore = _game.Score;
                SaveStore.Save(_saveData);
            }
        }
        else if (result == GameStepResult.Reset)
        {
            ResetSpeed();
        }

        Invalidate();
    }

    private void DrawGrid(Graphics g)
    {
        using var pen = new Pen(_settings.GridColor);
        int size = _settings.CellSize;
        for (int x = 0; x < Width; x += size)
        {
            g.DrawLine(pen, x, 0, x, Height);
        }

        for (int y = 0; y < Height; y += size)
        {
            g.DrawLine(pen, 0, y, Width, y);
        }
    }

    private void DrawFood(Graphics g)
    {
        var food = _game.Food;
        int size = _settings.CellSize;
        using var brush = new SolidBrush(_settings.FoodColor);
        g.FillRectangle(brush, food.X * size, food.Y * size, size, size);
    }

    private void DrawSnake(Graphics g)
    {
        int size = _settings.CellSize;
        using var headBrush = new SolidBrush(_settings.HeadColor);
        using var bodyBrush = new SolidBrush(_settings.SnakeColor);

        for (int i = 0; i < _game.Segments.Count; i++)
        {
            var segment = _game.Segments[i];
            g.FillRectangle(i == 0 ? headBrush : bodyBrush, segment.X * size, segment.Y * size, size, size);
        }
    }

    private void DrawStatus(Graphics g)
    {
        string mode = _manualMode ? "MANUAL" : "AUTO";
        string text =
            $"{mode}  |  Score: {_game.Score}  |  Recorde: {_saveData.HighScore}  |  Velocidade: {_currentFps} FPS\n" +
            "Ctrl+Alt+S alterna controle  |  WASD/SETAS movem  |  Ctrl+Alt+P pausa  |  Ctrl+Alt+Q sai";
        using var brush = new SolidBrush(_settings.TextColor);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Near
        };
        var primary = Screen.PrimaryScreen!.Bounds;
        int primaryLeft = primary.Left - Bounds.Left;
        Rectangle topRect = new(primaryLeft, 16, primary.Width, 100);
        g.DrawString(text, Font, brush, topRect, format);
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Toggle Manual (Ctrl+Alt+S)", null, (_, _) => ToggleManualMode());
        menu.Items.Add("Pause/Resume (Ctrl+Alt+P)", null, (_, _) => TogglePause());
        menu.Items.Add("Open Config Folder", null, (_, _) => OpenConfigFolder());
        menu.Items.Add("Exit (Ctrl+Alt+Q)", null, (_, _) => Close());
        return menu;
    }

    private void OpenConfigFolder()
    {
        string? folder = Path.GetDirectoryName(SettingsStore.SettingsPath);
        if (folder is null)
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = folder,
            UseShellExecute = true
        });
    }

    private void ToggleManualMode()
    {
        _manualMode = !_manualMode;
        UpdateTrayText();
    }

    private void TogglePause()
    {
        _isPaused = !_isPaused;
        UpdateTrayText();
    }

    private void UpdateTrayText()
    {
        string mode = _manualMode ? "Manual" : "Auto";
        string paused = _isPaused ? "Paused" : "Running";
        _notifyIcon.Text = $"Snake Wallpaper - {mode} - {paused}";
    }

    private void OnGlobalKeyDown(Keys key)
    {
        bool ctrlAltPressed = NativeMethods.IsCtrlAltPressed();

        if (ctrlAltPressed && key == Keys.S)
        {
            if (!_toggleShortcutHeld)
            {
                _toggleShortcutHeld = true;
                ToggleManualMode();
            }

            return;
        }

        if (ctrlAltPressed && key == Keys.P)
        {
            if (!_pauseShortcutHeld)
            {
                _pauseShortcutHeld = true;
                TogglePause();
            }

            return;
        }

        if (ctrlAltPressed && key == Keys.Q)
        {
            if (!_exitShortcutHeld)
            {
                _exitShortcutHeld = true;
                BeginShutdown();
            }

            return;
        }

        if (!_manualMode)
        {
            return;
        }

        Direction? direction = key switch
        {
            Keys.Up or Keys.W => Direction.Up,
            Keys.Down or Keys.S => Direction.Down,
            Keys.Left or Keys.A => Direction.Left,
            Keys.Right or Keys.D => Direction.Right,
            _ => null
        };

        if (direction is null)
        {
            return;
        }

        _game.SetManualDirection(direction.Value);
    }

    private void OnGlobalKeyUp(Keys key)
    {
        if (key == Keys.S)
        {
            _toggleShortcutHeld = false;
        }
        else if (key == Keys.P)
        {
            _pauseShortcutHeld = false;
        }
        else if (key == Keys.Q)
        {
            _exitShortcutHeld = false;
        }
    }

    private void UpdateSpeed()
    {
        int calculatedFps = (int)Math.Round(_settings.Fps + (_game.Score * _settings.FpsStepPerFood));
        int maxFps = Math.Max(_settings.Fps, _settings.MaxFps);
        _currentFps = Math.Clamp(calculatedFps, _settings.Fps, maxFps);
        _timer.Interval = FpsToInterval(_currentFps);
    }

    private void ResetSpeed()
    {
        _currentFps = Math.Max(1, _settings.Fps);
        _timer.Interval = FpsToInterval(_currentFps);
    }

    private static int FpsToInterval(int fps)
    {
        return Math.Max(15, (int)Math.Round(1000.0 / Math.Max(1, fps)));
    }

    private void BeginShutdown()
    {
        _timer.Stop();
        Close();
    }
}

internal enum Direction
{
    Up,
    Down,
    Left,
    Right
}

internal enum GameStepResult
{
    None,
    AteFood,
    Reset
}

internal sealed class SnakeGame
{
    private readonly AppSettings _settings;
    private readonly Random _random;
    private readonly int _gridWidth;
    private readonly int _gridHeight;
    private Direction _direction;
    private Direction _nextDirection;
    private int _autoTurnCooldownTicksLeft;

    public SnakeGame(AppSettings settings, Random random, int gridWidth, int gridHeight)
    {
        _settings = settings;
        _random = random;
        _gridWidth = gridWidth;
        _gridHeight = gridHeight;
        int startX = gridWidth / 2;
        int startY = gridHeight / 2;
        Segments = new List<Point> { new(startX, startY), new(startX - 1, startY), new(startX - 2, startY) };
        _direction = Direction.Right;
        _nextDirection = _direction;
        Food = SpawnFood();
    }

    public List<Point> Segments { get; }

    public Point Food { get; private set; }

    public int Score { get; private set; }

    public void SetManualDirection(Direction direction)
    {
        if (IsOpposite(_direction, direction))
        {
            return;
        }

        _nextDirection = direction;
    }

    public GameStepResult Step(bool manualMode)
    {
        if (!manualMode)
        {
            _nextDirection = ChooseAutoDirection();
        }

        _direction = _nextDirection;
        Point newHead = Wrap(Move(Segments[0], _direction));

        if (WillCollideSelf(newHead))
        {
            Reset();
            return GameStepResult.Reset;
        }

        Segments.Insert(0, newHead);

        if (newHead == Food)
        {
            Score++;
            Food = SpawnFood();
            return GameStepResult.AteFood;
        }

        Segments.RemoveAt(Segments.Count - 1);
        return GameStepResult.None;
    }

    private void Reset()
    {
        Segments.Clear();
        int startX = _gridWidth / 2;
        int startY = _gridHeight / 2;
        Segments.AddRange(new[] { new Point(startX, startY), new Point(startX - 1, startY), new Point(startX - 2, startY) });
        _direction = Direction.Right;
        _nextDirection = _direction;
        _autoTurnCooldownTicksLeft = 0;
        Score = 0;
        Food = SpawnFood();
    }

    private Direction ChooseAutoDirection()
    {
        Direction chosen = _direction;

        if (_autoTurnCooldownTicksLeft > 0)
        {
            _autoTurnCooldownTicksLeft--;
        }

        int turnChance = Math.Clamp(_settings.AutoTurnChancePercent, 0, 100);
        int turnCooldown = Math.Max(0, _settings.AutoTurnCooldownTicks);
        if (_autoTurnCooldownTicksLeft == 0)
        {
            int roll = _random.Next(100);
            if (roll < turnChance)
            {
                chosen = _random.Next(2) == 0 ? TurnLeft(_direction) : TurnRight(_direction);
                _autoTurnCooldownTicksLeft = turnCooldown;
            }
        }

        if (!WillCollideSelf(Wrap(Move(Segments[0], _direction))))
        {
            if (!WillCollideSelf(Wrap(Move(Segments[0], chosen))))
            {
                return chosen;
            }

            return _direction;
        }

        if (!WillCollideSelf(Wrap(Move(Segments[0], chosen))))
        {
            return chosen;
        }

        Direction[] fallback =
        {
            _direction,
            TurnLeft(_direction),
            TurnRight(_direction),
            Opposite(_direction)
        };

        foreach (Direction direction in fallback.OrderBy(_ => _random.Next()))
        {
            if (!WillCollideSelf(Wrap(Move(Segments[0], direction))))
            {
                return direction;
            }
        }

        return _direction;
    }

    private Point SpawnFood()
    {
        int width = Math.Max(5, _gridWidth);
        int height = Math.Max(5, _gridHeight);

        while (true)
        {
            var p = new Point(_random.Next(0, width), _random.Next(0, height));
            if (!Segments.Contains(p))
            {
                return p;
            }
        }
    }

    private bool WillCollideSelf(Point point)
    {
        return Segments.Contains(point);
    }

    private Point Wrap(Point point)
    {
        int width = Math.Max(5, _gridWidth);
        int height = Math.Max(5, _gridHeight);
        int x = point.X;
        int y = point.Y;

        if (x < 0)
        {
            x = width - 1;
        }
        else if (x >= width)
        {
            x = 0;
        }

        if (y < 0)
        {
            y = height - 1;
        }
        else if (y >= height)
        {
            y = 0;
        }

        return new Point(x, y);
    }

    private static Point Move(Point p, Direction direction) => direction switch
    {
        Direction.Up => new Point(p.X, p.Y - 1),
        Direction.Down => new Point(p.X, p.Y + 1),
        Direction.Left => new Point(p.X - 1, p.Y),
        Direction.Right => new Point(p.X + 1, p.Y),
        _ => p
    };

    private static bool IsOpposite(Direction current, Direction next) =>
        (current == Direction.Up && next == Direction.Down) ||
        (current == Direction.Down && next == Direction.Up) ||
        (current == Direction.Left && next == Direction.Right) ||
        (current == Direction.Right && next == Direction.Left);

    private static Direction TurnLeft(Direction direction) => direction switch
    {
        Direction.Up => Direction.Left,
        Direction.Left => Direction.Down,
        Direction.Down => Direction.Right,
        Direction.Right => Direction.Up,
        _ => direction
    };

    private static Direction TurnRight(Direction direction) => direction switch
    {
        Direction.Up => Direction.Right,
        Direction.Right => Direction.Down,
        Direction.Down => Direction.Left,
        Direction.Left => Direction.Up,
        _ => direction
    };

    private static Direction Opposite(Direction direction) => direction switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        Direction.Right => Direction.Left,
        _ => direction
    };
}

internal static class DesktopWallpaperHost
{
    public static void AttachToDesktop(IntPtr window)
    {
        IntPtr progman = NativeMethods.FindWindow("Progman", null);
        NativeMethods.SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, 0, 1000, out _);

        IntPtr workerw = IntPtr.Zero;
        NativeMethods.EnumWindows((topHandle, _) =>
        {
            IntPtr shellView = NativeMethods.FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView != IntPtr.Zero)
            {
                workerw = NativeMethods.FindWindowEx(IntPtr.Zero, topHandle, "WorkerW", null);
            }

            return true;
        }, IntPtr.Zero);

        if (workerw != IntPtr.Zero)
        {
            NativeMethods.SetParent(window, workerw);
        }
        else if (progman != IntPtr.Zero)
        {
            NativeMethods.SetParent(window, progman);
        }
    }

    public static void DetachFromDesktop(IntPtr window)
    {
        if (window == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.SetParent(window, IntPtr.Zero);
    }

    public static void RefreshDesktop()
    {
        IntPtr progman = NativeMethods.FindWindow("Progman", null);
        if (progman != IntPtr.Zero)
        {
            NativeMethods.RedrawWindow(
                progman,
                IntPtr.Zero,
                IntPtr.Zero,
                NativeMethods.RDW_INVALIDATE | NativeMethods.RDW_ERASE | NativeMethods.RDW_ALLCHILDREN | NativeMethods.RDW_UPDATENOW);
        }

        IntPtr shellTray = NativeMethods.FindWindow("Shell_TrayWnd", null);
        if (shellTray != IntPtr.Zero)
        {
            NativeMethods.RedrawWindow(
                shellTray,
                IntPtr.Zero,
                IntPtr.Zero,
                NativeMethods.RDW_INVALIDATE | NativeMethods.RDW_ERASE | NativeMethods.RDW_ALLCHILDREN | NativeMethods.RDW_UPDATENOW);
        }
    }
}

internal static class ForegroundWindowDetector
{
    public static bool IsForegroundFullscreen(IntPtr wallpaperHandle)
    {
        IntPtr hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        if (hwnd == wallpaperHandle)
        {
            return false;
        }

        if (NativeMethods.GetShellWindow() == hwnd)
        {
            return false;
        }

        var className = NativeMethods.GetClassNameSafe(hwnd);
        if (className is "Progman" or "WorkerW" or "Shell_TrayWnd")
        {
            return false;
        }

        if (!NativeMethods.GetWindowRect(hwnd, out var rect))
        {
            return false;
        }

        if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd))
        {
            return false;
        }

        Rectangle window = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        return Screen.AllScreens.Any(screen =>
            window.Left <= screen.Bounds.Left &&
            window.Top <= screen.Bounds.Top &&
            window.Right >= screen.Bounds.Right &&
            window.Bottom >= screen.Bounds.Bottom);
    }
}

internal static class IconProvider
{
    public static Icon LoadAppIcon()
    {
        string iconPath = Path.Combine(AppContext.BaseDirectory, "app.ico");
        if (File.Exists(iconPath))
        {
            return new Icon(iconPath);
        }

        return SystemIcons.Application;
    }
}

internal sealed class KeyboardHook : IDisposable
{
    private readonly NativeMethods.LowLevelKeyboardProc _proc;
    private readonly IntPtr _hook;

    public KeyboardHook()
    {
        _proc = HookCallback;
        _hook = NativeMethods.SetWindowsHookEx(13, _proc, IntPtr.Zero, 0);
    }

    public event Action<Keys>? KeyDown;
    public event Action<Keys>? KeyUp;

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)NativeMethods.WM_KEYDOWN)
        {
            int vkCode = Marshal.ReadInt32(lParam);
            KeyDown?.Invoke((Keys)vkCode);
        }
        else if (nCode >= 0 && wParam == (IntPtr)NativeMethods.WM_KEYUP)
        {
            int vkCode = Marshal.ReadInt32(lParam);
            KeyUp?.Invoke((Keys)vkCode);
        }

        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }
}

internal static class NativeMethods
{
    public const int WM_HOTKEY = 0x0312;
    public const int WM_KEYDOWN = 0x0100;
    public const int WM_KEYUP = 0x0101;
    public const uint RDW_INVALIDATE = 0x0001;
    public const uint RDW_ERASE = 0x0004;
    public const uint RDW_ALLCHILDREN = 0x0080;
    public const uint RDW_UPDATENOW = 0x0100;
    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    public static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);

    [DllImport("user32.dll")]
    public static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string className, string? windowTitle);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

    [DllImport("user32.dll")]
    public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr lpdwResult);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

    public static string GetClassNameSafe(IntPtr hwnd)
    {
        var sb = new System.Text.StringBuilder(256);
        int len = GetClassName(hwnd, sb, sb.Capacity);
        return len > 0 ? sb.ToString() : string.Empty;
    }

    public static bool IsCtrlAltPressed()
    {
        bool ctrl = (GetAsyncKeyState((int)Keys.ControlKey) & 0x8000) != 0;
        bool alt = (GetAsyncKeyState((int)Keys.Menu) & 0x8000) != 0;
        return ctrl && alt;
    }
}
