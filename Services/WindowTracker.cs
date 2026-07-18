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
    public WindowInfo? GetWindowInfo(IntPtr hWnd)
    {
        try
        {
            if (!User32.GetWindowRect(hWnd, out RECT rect))
                return null;
            
            var titleBuilder = new System.Text.StringBuilder(256);
            User32.GetWindowText(hWnd, titleBuilder, titleBuilder.Capacity);
            
            var classNameBuilder = new System.Text.StringBuilder(256);
            User32.GetClassName(hWnd, classNameBuilder, classNameBuilder.Capacity);
            
            User32.GetWindowThreadProcessId(hWnd, out uint processId);
            
            return new WindowInfo
            {
                Handle = hWnd,
                Title = titleBuilder.ToString(),
                ClassName = classNameBuilder.ToString(),
                ProcessId = (int)processId,
                Rect = rect,
                IsVisible = User32.IsWindowVisible(hWnd),
                IsMinimized = User32.IsIconic(hWnd),
                IsMaximized = User32.IsZoomed(hWnd)
            };
        }
        catch
        {
            return null;
        }
    }
    
    /// <summary>
    /// 判断窗口是否有效且应该被管理
    /// </summary>
    private bool IsWindowValid(IntPtr hWnd)
    {
        if (!User32.IsWindowVisible(hWnd))
            return false;
        
        // 跳过最小化的窗口
        if (User32.IsIconic(hWnd))
            return false;
        
        // 获取窗口样式
        uint style = User32.GetWindowLong(hWnd, User32.GWL_STYLE);
        uint exStyle = User32.GetWindowLong(hWnd, User32.GWL_EXSTYLE);
        
        // 跳过没有标题栏的窗口
        if ((style & User32.WS_CAPTION) == 0)
            return false;
        
        // 跳过工具窗口
        if ((exStyle & User32.WS_EX_TOOLWINDOW) != 0)
            return false;
        
        // 检查窗口标题
        int length = User32.GetWindowTextLength(hWnd);
        if (length == 0)
            return false;
        
        return true;
    }
    
    /// <summary>
    /// 判断窗口是否靠近边缘
    /// </summary>
    public EdgeType? GetNearEdge(IntPtr hWnd, int snapDistance)
    {
        var screenBounds = ScreenHelper.GetScreenBounds(hWnd);
        if (!User32.GetWindowRect(hWnd, out RECT rect))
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
        
        bool isMoving = oldInfo.Left != newInfo.Left || oldInfo.Top != newInfo.Top;
        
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
