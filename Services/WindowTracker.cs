using System.Text;
using AnotherSide.Models;
using AnotherSide.Native;
using AnotherSide.Helpers;

namespace AnotherSide.Services;

/// <summary>
/// 窗口追踪器 - 负责获取和监控窗口状态
/// </summary>
public class WindowTracker
{
    private readonly Dictionary<IntPtr, WindowInfo> _windowCache = new();
    
    /// <summary>
    /// 获取所有可见窗口
    /// </summary>
    public List<WindowInfo> GetAllWindows()
    {
        var windows = new List<WindowInfo>();
        
        User32.EnumWindows((hWnd, _) =>
        {
            if (!IsWindowValid(hWnd)) return true;
            var info = GetWindowInfo(hWnd);
            if (info != null)
            {
                windows.Add(info);
            }
            return true;
        }, IntPtr.Zero);
        
        return windows;
    }
    
    /// <summary>
    /// 获取指定窗口信息
    /// </summary>
    public static WindowInfo? GetWindowInfo(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return null;

        if (!User32.GetWindowRect(hWnd, out var rect))
            return null; // 或者抛出 Win32Exception

        var titleLength = User32.GetWindowTextLengthW(hWnd);
        var titleBuilder = new StringBuilder(titleLength + 1);
        if (User32.GetWindowText(hWnd, titleBuilder, titleBuilder.Capacity) == 0)
            titleBuilder.Clear(); // 可能无标题

        const int classLength = 256; // GetClassName 无直接长度函数，可用 256 或循环尝试
        var classBuilder = new StringBuilder(classLength + 1);
        if (User32.GetClassName(hWnd, classBuilder, classBuilder.Capacity) == 0)
            classBuilder.Clear();

        User32.GetWindowThreadProcessId(hWnd, out var processId);

        return new WindowInfo
        {
            Handle = hWnd,
            Title = titleBuilder.ToString(),
            ClassName = classBuilder.ToString(),
            ProcessId = (int)processId,
            Rect = rect,
            IsVisible = User32.IsWindowVisible(hWnd),
            IsMinimized = User32.IsIconic(hWnd),
            IsMaximized = User32.IsZoomed(hWnd)
        };
    }   
    
    /// <summary>
    /// 判断窗口是否有效且应该被管理
    /// </summary>
    private static bool IsWindowValid(IntPtr hWnd)
    {
        if (!User32.IsWindowVisible(hWnd))
            return false;
        
        // 跳过最小化的窗口
        if (User32.IsIconic(hWnd))
            return false;
        
        // 获取窗口样式
        var style = User32.GetWindowLongPtrW(hWnd, User32.GWL_STYLE);
        var exStyle = User32.GetWindowLongPtrW(hWnd, User32.GWL_EXSTYLE);
        
        // 跳过没有标题栏的窗口
        if ((style & User32.WS_CAPTION) == 0)
            return false;
        
        // 跳过工具窗口
        if ((exStyle & User32.WS_EX_TOOLWINDOW) != 0)
            return false;
        
        // 检查窗口标题
        var length = User32.GetWindowTextLengthW(hWnd);
        if (length == 0)
            return false;
        
        return true;
    }
    
    // 判断窗口是否靠近边缘
    public static EdgeType? GetNearEdge(IntPtr hWnd, int snapDistance)
    {
        var screenBounds = ScreenHelper.GetScreenBounds(hWnd);
        if (!User32.GetWindowRect(hWnd, out var rect))
            return null;
        
        var windowRect = new Rectangle(rect.Left, rect.Top, rect.Width, rect.Height);
        
        // 先检查角落
        var corner = MathHelper.GetNearCorner(windowRect, screenBounds, snapDistance);
        if (corner.HasValue)
            return corner;
        
        // 再检查边缘
        if (MathHelper.IsNearEdge(windowRect, EdgeType.Left, screenBounds, snapDistance))
            return EdgeType.Left;
        if (MathHelper.IsNearEdge(windowRect, EdgeType.Right, screenBounds, snapDistance))
            return EdgeType.Right;
        if (MathHelper.IsNearEdge(windowRect, EdgeType.Top, screenBounds, snapDistance))
            return EdgeType.Top;
        if (MathHelper.IsNearEdge(windowRect, EdgeType.Bottom, screenBounds, snapDistance))
            return EdgeType.Bottom;
        
        return null;
    }
    
    /// <summary>
    /// 判断窗口是否在移动
    /// </summary>
    public bool IsWindowMoving(IntPtr hWnd)
    {
        if (!_windowCache.TryGetValue(hWnd, out var oldInfo))
        {
            // 首次记录
            var info = GetWindowInfo(hWnd);
            if (info != null)
            {
                _windowCache[hWnd] = info;
            }
            return false;
        }
        
        var newInfo = GetWindowInfo(hWnd);
        if (newInfo == null)
            return false;
        
        var isMoving = oldInfo.Left != newInfo.Left || oldInfo.Top != newInfo.Top;
        
        // 更新缓存
        _windowCache[hWnd] = newInfo;
        
        return isMoving;
    }
    
    /// <summary>
    /// 清理缓存
    /// </summary>
    public void ClearCache()
    {
        _windowCache.Clear();
    }
}
