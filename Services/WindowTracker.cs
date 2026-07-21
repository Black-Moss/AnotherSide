using System.Text;
using AnotherSide.Helpers;
using AnotherSide.Models;
using AnotherSide.Native;

namespace AnotherSide.Services;

// 窗口追踪器 - 负责获取和监控窗口状态
public class WindowTracker
{
    private readonly Dictionary<IntPtr, WindowInfo> _windowCache = new();

    // 获取所有可见窗口
    public static List<WindowInfo> GetAllWindows()
    {
        var windows = new List<WindowInfo>();

        User32.EnumWindows((hWnd, _) =>
        {
            if (!IsWindowValid(hWnd)) return true;
            var info = GetWindowInfo(hWnd);
            if (info != null) windows.Add(info);
            return true;
        }, IntPtr.Zero);

        return windows;
    }

    // 获取指定窗口信息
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

    // 判断窗口是否有效且应该被管理
    private static bool IsWindowValid(IntPtr hWnd)
    {
        if (!User32.IsWindowVisible(hWnd))
            return false;

        // 跳过最小化的窗口
        if (User32.IsIconic(hWnd))
            return false;

        // 跳过最大化的窗口（最大化窗口无法正常吸附）
        if (User32.IsZoomed(hWnd))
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

    /// <summary>
    /// 检查窗口是否被过滤器允许（标题过滤 + 应用过滤）
    /// </summary>
    public static bool IsWindowAllowed(IntPtr hWnd, FilterSettings filter)
    {
        if (filter == null) return true;

        // === 标题过滤 ===
        var length = User32.GetWindowTextLengthW(hWnd);
        var title = "";
        if (length > 0)
        {
            var titleBuilder = new StringBuilder(length + 1);
            User32.GetWindowText(hWnd, titleBuilder, titleBuilder.Capacity);
            title = titleBuilder.ToString();
        }

        // 标题黑名单优先
        if (filter.TitleBlackList.Count > 0 && title.Length > 0)
        {
            foreach (var pattern in filter.TitleBlackList)
            {
                if (title.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
        }

        // 标题白名单：非空则只允许匹配
        if (filter.TitleWhiteList.Count > 0)
        {
            var titleMatch = false;
            foreach (var pattern in filter.TitleWhiteList)
            {
                if (title.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    titleMatch = true;
                    break;
                }
            }
            if (!titleMatch) return false;
        }

        // === 应用过滤 ===
        var exeName = GetProcessExeName(hWnd);

        // 应用黑名单优先
        if (filter.AppBlackList.Count > 0 && exeName.Length > 0)
        {
            foreach (var pattern in filter.AppBlackList)
            {
                if (exeName.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
        }

        // 应用白名单：非空则只允许匹配
        if (filter.AppWhiteList.Count > 0)
        {
            var appMatch = false;
            foreach (var pattern in filter.AppWhiteList)
            {
                if (exeName.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    appMatch = true;
                    break;
                }
            }
            if (!appMatch) return false;
        }

        return true;
    }

    /// <summary>
    /// 获取窗口所属进程的 .exe 名称
    /// </summary>
    private static string GetProcessExeName(IntPtr hWnd)
    {
        try
        {
            User32.GetWindowThreadProcessId(hWnd, out var processId);
            if (processId == 0) return "";
            var process = System.Diagnostics.Process.GetProcessById((int)processId);
            var modulePath = process.MainModule?.FileName;
            if (string.IsNullOrEmpty(modulePath)) return "";
            return Path.GetFileName(modulePath); // 只取文件名，如 "notepad.exe"
        }
        catch
        {
            return "";
        }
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

    // 判断窗口是否在移动
    public bool IsWindowMoving(IntPtr hWnd)
    {
        if (!_windowCache.TryGetValue(hWnd, out var oldInfo))
        {
            // 首次记录
            var info = GetWindowInfo(hWnd);
            if (info != null) _windowCache[hWnd] = info;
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

    // 清理缓存
    public void ClearCache()
    {
        _windowCache.Clear();
    }
}