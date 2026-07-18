using AnotherSide.Models;
using AnotherSide.Native;

namespace AnotherSide.Helpers;

/// <summary>
/// 屏幕辅助类
/// </summary>
public static class ScreenHelper
{
    /// <summary>
    /// 获取指定窗口所在的屏幕
    /// </summary>
    public static Screen? GetScreen(IntPtr hWnd)
    {
        var monitor = Native.NativeMethods.MonitorFromWindow(hWnd, Native.NativeMethods.MONITOR_DEFAULTTONEAREST);
        var monitorInfo = new Native.NativeMethods.MONITORINFO();
        monitorInfo.cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(monitorInfo);
        
        if (Native.NativeMethods.GetMonitorInfo(monitor, ref monitorInfo))
        {
            var rect = monitorInfo.rcMonitor;
            return Screen.FromRectangle(new Rectangle(rect.Left, rect.Top, rect.Width, rect.Height));
        }
        
        return Screen.PrimaryScreen;
    }
    
    /// <summary>
    /// 获取屏幕工作区域（排除任务栏）
    /// </summary>
    public static Rectangle GetWorkingArea(IntPtr hWnd)
    {
        var screen = GetScreen(hWnd);
        return screen?.WorkingArea ?? Screen.PrimaryScreen.WorkingArea;
    }
    
    /// <summary>
    /// 获取屏幕边界
    /// </summary>
    public static Rectangle GetScreenBounds(IntPtr hWnd)
    {
        var screen = GetScreen(hWnd);
        return screen?.Bounds ?? Screen.PrimaryScreen.Bounds;
    }
    
    /// <summary>
    /// 获取任务栏位置
    /// </summary>
    public static AnotherSide.Native.Shell32.APPBARDATA? GetTaskbarPosition()
    {
        var abd = new AnotherSide.Native.Shell32.APPBARDATA();
        abd.cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(abd);
        
        IntPtr result = AnotherSide.Native.Shell32.SHAppBarMessage(AnotherSide.Native.Shell32.ABM_GETTASKBARPOS, ref abd);
        if (result != IntPtr.Zero)
        {
            return abd;
        }
        
        return null;
    }
    
    /// <summary>
    /// 获取任务栏边缘
    /// </summary>
    public static AnotherSide.Models.EdgeType? GetTaskbarEdge()
    {
        var pos = GetTaskbarPosition();
        if (pos.HasValue)
        {
            return pos.Value.uEdge switch
            {
                AnotherSide.Native.Shell32.ABE_LEFT => AnotherSide.Models.EdgeType.Left,
                AnotherSide.Native.Shell32.ABE_TOP => AnotherSide.Models.EdgeType.Top,
                AnotherSide.Native.Shell32.ABE_RIGHT => AnotherSide.Models.EdgeType.Right,
                AnotherSide.Native.Shell32.ABE_BOTTOM => AnotherSide.Models.EdgeType.Bottom,
                _ => null
            };
        }
        
        // 默认任务栏在底部
        return AnotherSide.Models.EdgeType.Bottom;
    }
}

/// <summary>
/// 数学计算辅助
/// </summary>
public static class MathHelper
{
    /// <summary>
    /// 计算两点距离
    /// </summary>
    public static double Distance(Point p1, Point p2)
    {
        int dx = p1.X - p2.X;
        int dy = p1.Y - p2.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
    
    /// <summary>
    /// 计算矩形到边缘的距离
    /// </summary>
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
    
    /// <summary>
    /// 判断矩形是否靠近边缘
    /// </summary>
    public static bool IsNearEdge(Rectangle rect, EdgeType edge, Rectangle screenBounds, int threshold)
    {
        return DistanceToEdge(rect, edge, screenBounds) <= threshold;
    }
    
    /// <summary>
    /// 判断矩形是否靠近角落
    /// </summary>
    public static EdgeType? GetNearCorner(Rectangle rect, Rectangle screenBounds, int threshold)
    {
        bool nearLeft = IsNearEdge(rect, EdgeType.Left, screenBounds, threshold);
        bool nearRight = IsNearEdge(rect, EdgeType.Right, screenBounds, threshold);
        bool nearTop = IsNearEdge(rect, EdgeType.Top, screenBounds, threshold);
        bool nearBottom = IsNearEdge(rect, EdgeType.Bottom, screenBounds, threshold);
        
        if (nearTop && nearLeft) return EdgeType.TopLeft;
        if (nearTop && nearRight) return EdgeType.TopRight;
        if (nearBottom && nearLeft) return EdgeType.BottomLeft;
        if (nearBottom && nearRight) return EdgeType.BottomRight;
        
        return null;
    }
}
