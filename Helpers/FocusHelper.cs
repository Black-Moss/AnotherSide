using AnotherSide.Native;

namespace AnotherSide.Helpers;

/// <summary>
///     焦点管理工具类
///     组合使用 AttachThreadInput + keybd_event 确保焦点切换可靠
/// </summary>
public static class FocusHelper
{
    /// <summary>
    ///     将指定窗口带到前台并获取焦点
    /// </summary>
    public static void BringToFront(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero || !User32.IsWindowVisible(hWnd))
            return;

        // 如果已经是前台窗口，无需操作
        if (User32.GetForegroundWindow() == hWnd)
            return;

        // 第一步：尝试 AttachThreadInput 方式
        var targetThread = User32.GetWindowThreadProcessId(hWnd, out _);
        var currentThread = User32.GetCurrentThreadId();

        var threadsAttached = false;
        try
        {
            if (targetThread != currentThread)
                threadsAttached = User32.AttachThreadInput(currentThread, targetThread, true);

            User32.SetForegroundWindow(hWnd);
        }
        finally
        {
            if (threadsAttached)
                User32.AttachThreadInput(currentThread, targetThread, false);
        }

        // 检查是否成功
        if (User32.GetForegroundWindow() == hWnd)
            return;

        // 第二步：AttachThreadInput 失败（桌面/全屏场景），用 keybd_event 兜底
        User32.keybd_event(User32.VK_MENU, 0, 0, 0);
        User32.keybd_event(User32.VK_MENU, 0, User32.KEYEVENTF_KEYUP, 0);
        User32.SetForegroundWindow(hWnd);
    }
}