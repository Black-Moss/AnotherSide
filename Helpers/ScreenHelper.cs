using System.Runtime.InteropServices;
using System.Text;
using AnotherSide.Models;
using AnotherSide.Native;

namespace AnotherSide.Helpers;

// 屏幕辅助类
public static class ScreenHelper
{
    // 获取指定窗口所在的屏幕
    public static Screen? GetScreen(IntPtr hWnd)
    {
        var monitor = NativeMethods.MonitorFromWindow(hWnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var monitorInfo = new NativeMethods.MONITORINFO();
        monitorInfo.cbSize = (uint)Marshal.SizeOf(monitorInfo);

        if (!NativeMethods.GetMonitorInfoW(monitor, ref monitorInfo)) return Screen.PrimaryScreen!;
        var rect = monitorInfo.rcMonitor;
        return Screen.FromRectangle(new Rectangle(rect.Left, rect.Top, rect.Width, rect.Height));
    }

    // 获取屏幕工作区域（排除任务栏）
    public static Rectangle GetWorkingArea(IntPtr hWnd)
    {
        var screen = GetScreen(hWnd);
        return screen?.WorkingArea ?? Screen.PrimaryScreen!.WorkingArea;
    }

    // 获取屏幕边界
    public static Rectangle GetScreenBounds(IntPtr hWnd)
    {
        var screen = GetScreen(hWnd);
        return screen?.Bounds ?? Screen.PrimaryScreen!.Bounds;
    }

    // 获取任务栏位置
    public static Shell32.APPBARDATA? GetTaskbarPosition()
    {
        var abd = new Shell32.APPBARDATA();
        abd.cbSize = (uint)Marshal.SizeOf(abd);

        var result = Shell32.SHAppBarMessage(Shell32.ABM_GETTASKBARPOS, ref abd);
        if (result != IntPtr.Zero) return abd;

        return null;
    }

    // 获取任务栏边缘
    public static EdgeType? GetTaskbarEdge()
    {
        var pos = GetTaskbarPosition();
        if (pos.HasValue)
            return pos.Value.uEdge switch
            {
                Shell32.ABE_LEFT => EdgeType.Left,
                Shell32.ABE_TOP => EdgeType.Top,
                Shell32.ABE_RIGHT => EdgeType.Right,
                Shell32.ABE_BOTTOM => EdgeType.Bottom,
                _ => null
            };

        // 默认任务栏在底部
        return EdgeType.Bottom;
    }

    /// <summary>
    ///     检测指定窗口是否处于全屏状态（最大化 或 覆盖整个屏幕）
    ///     排除桌面窗口和任务栏
    /// </summary>
    public static bool IsWindowFullscreen(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero) return false;

        // 排除桌面窗口（Explorer 的 WorkerW/Progman）
        if (IsDesktopWindow(hWnd))
            return false;

        // 最大化窗口覆盖整个屏幕
        if (User32.IsZoomed(hWnd))
            return true;

        // 无边框窗口覆盖整个屏幕
        if (!User32.GetWindowRect(hWnd, out var rect)) return false;
        var bounds = GetScreenBounds(hWnd);
        return rect.Left <= bounds.Left && rect.Top <= bounds.Top &&
               rect.Right >= bounds.Right && rect.Bottom >= bounds.Bottom;
    }

    /// <summary>
    ///     检测指定窗口是否是桌面窗口
    /// </summary>
    private static bool IsDesktopWindow(IntPtr hWnd)
    {
        // 检查窗口类名（桌面窗口的类名是 "WorkerW" 或 "Progman"）
        var className = new StringBuilder(256);
        _ = User32.GetClassName(hWnd, className, 256);
        var name = className.ToString();
        return name is "WorkerW" or "Progman" or "Shell_TrayWnd";
    }
}

// 数学计算辅助
public static class MathHelper
{
    // 计算两点距离
    public static double Distance(Point p1, Point p2)
    {
        var dx = p1.X - p2.X;
        var dy = p1.Y - p2.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // 计算矩形到边缘的距离
    public static int DistanceToEdge(Rectangle rect, EdgeType edge, Rectangle screenBounds)
    {
        return edge switch
        {
            EdgeType.Left => Math.Abs(rect.Left - screenBounds.Left),
            EdgeType.Right => Math.Abs(rect.Right - screenBounds.Right),
            EdgeType.Top => Math.Abs(rect.Top - screenBounds.Top),
            EdgeType.Bottom => Math.Abs(rect.Bottom - screenBounds.Bottom),
            _ => int.MaxValue
        };
    }

    // 判断矩形是否靠近边缘
    public static bool IsNearEdge(Rectangle rect, EdgeType edge, Rectangle screenBounds, int threshold)
    {
        return DistanceToEdge(rect, edge, screenBounds) <= threshold;
    }

    // 判断矩形是否靠近角落
    public static EdgeType? GetNearCorner(Rectangle rect, Rectangle screenBounds, int threshold)
    {
        var nearLeft = IsNearEdge(rect, EdgeType.Left, screenBounds, threshold);
        var nearRight = IsNearEdge(rect, EdgeType.Right, screenBounds, threshold);
        var nearTop = IsNearEdge(rect, EdgeType.Top, screenBounds, threshold);
        var nearBottom = IsNearEdge(rect, EdgeType.Bottom, screenBounds, threshold);

        return nearTop switch
        {
            true when nearLeft => EdgeType.TopLeft,
            true when nearRight => EdgeType.TopRight,
            _ => nearBottom switch
            {
                true when nearLeft => EdgeType.BottomLeft,
                true when nearRight => EdgeType.BottomRight,
                _ => null
            }
        };
    }
}