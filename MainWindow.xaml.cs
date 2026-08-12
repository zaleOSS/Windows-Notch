using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Application = System.Windows.Application;
using Forms = System.Windows.Forms;

namespace Notch;

public partial class MainWindow : Window
{
    private Forms.NotifyIcon? _notifyIcon;
    private DispatcherTimer? _topmostTimer;

    private const int WM_WINDOWPOSCHANGING = 0x0046;
    private const int WM_DISPLAYCHANGE = 0x007E;
    private const int HWND_TOPMOST = -1;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        LocationChanged += OnLocationChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SetNotchPosition();

        var helper = new WindowInteropHelper(this);
        var hwnd = helper.Handle;

        // 点击穿透 + 不进入 Alt+Tab + 不激活
        SetClickThrough(hwnd);

        // 安装低级消息钩子，从系统层面卡死 Z-Order
        var source = HwndSource.FromHwnd(hwnd);
        source?.AddHook(WndProc);

        // 强制置顶
        ForceTopmost(hwnd);

        // 60fps 持续夺回置顶
        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _topmostTimer.Tick += (_, _) =>
        {
            ForceTopmost(hwnd);
            SetNotchPosition();
        };
        _topmostTimer.Start();

        // 系统托盘图标
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = CreateTrayIcon(),
            Visible = true,
            Text = "Notch - 右键退出"
        };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("退出", null, (_, _) =>
        {
            if (_notifyIcon != null) _notifyIcon.Visible = false;
            Application.Current.Shutdown();
        });
        _notifyIcon.ContextMenuStrip = menu;
    }

    private void SetNotchPosition()
    {
        var targetLeft = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        if (Math.Abs(Left - targetLeft) > 0.5 || Math.Abs(Top) > 0.5)
        {
            Left = targetLeft;
            Top = 0;
        }
    }

    private void OnLocationChanged(object? sender, EventArgs e)
    {
        SetNotchPosition();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_WINDOWPOSCHANGING)
        {
            // 只卡死层级：任何试图改变 Z-Order 的消息都强制改回 HWND_TOPMOST。
            // 位置交给 WPF 属性 + DispatcherTimer 处理，避免 DIP/像素坐标混用导致偏移。
            var pos = Marshal.PtrToStructure<WINDOWPOS>(lParam);
            if (pos.hwndInsertAfter != new IntPtr(HWND_TOPMOST))
            {
                pos.hwndInsertAfter = new IntPtr(HWND_TOPMOST);
                pos.flags &= ~SWP_NOZORDER;
                Marshal.StructureToPtr(pos, lParam, false);
                handled = true;
            }
        }
        else if (msg == WM_DISPLAYCHANGE)
        {
            SetNotchPosition();
            ForceTopmost(hwnd);
        }

        return IntPtr.Zero;
    }

    private static void SetClickThrough(IntPtr hwnd)
    {
        const int GWL_EXSTYLE = -20;
        const int WS_EX_TRANSPARENT = 0x00000020;
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_NOACTIVATE = 0x08000000;

        int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE,
            ex | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
    }

    private static void ForceTopmost(IntPtr hwnd)
    {
        SetWindowPos(hwnd, -2, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    private static System.Drawing.Icon CreateTrayIcon()
    {
        using var bmp = new System.Drawing.Bitmap(16, 16);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.Clear(System.Drawing.Color.Transparent);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var brush = new System.Drawing.SolidBrush(System.Drawing.Color.Black);
            g.FillRectangle(brush, 2, 5, 12, 6);
        }
        var hicon = bmp.GetHicon();
        return System.Drawing.Icon.FromHandle(hicon);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _topmostTimer?.Stop();
        if (_notifyIcon != null) _notifyIcon.Visible = false;
        base.OnClosing(e);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPOS
    {
        public IntPtr hwnd;
        public IntPtr hwndInsertAfter;
        public int x;
        public int y;
        public int cx;
        public int cy;
        public uint flags;
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, int hWndInsertAfter,
        int x, int y, int cx, int cy, uint uFlags);
}
