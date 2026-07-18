using System.Runtime.InteropServices;

namespace AnotherSide.Native;

/// <summary>
/// Shell32.dll API 封装
/// </summary>
public static class Shell32
{
    /// <summary>
    /// 获取任务栏位置
    /// </summary>
    [DllImport("shell32.dll")]
    public static extern IntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);
    
    public const uint ABM_GETTASKBARPOS = 0x00000005;
    
    [StructLayout(LayoutKind.Sequential)]
    public struct APPBARDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public RECT rc;
        public int lParam;
    }
    
    /// <summary>
    /// 任务栏边缘
    /// </summary>
    public const uint ABE_LEFT = 0;
    public const uint ABE_TOP = 1;
    public const uint ABE_RIGHT = 2;
    public const uint ABE_BOTTOM = 3;
}

/// <summary>
/// 其他原生方法
/// </summary>
public static class NativeMethods
{
    /// <summary>
    /// 获取鼠标位置
    /// </summary>
    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out POINT lpPoint);
    
    /// <summary>
    /// 设置鼠标位置
    /// </summary>
    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int X, int Y);
    
    /// <summary>
    /// 获取屏幕边界
    /// </summary>
    [DllImport("user32.dll")]
    public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
    
    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
    
    public const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
    
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFO
    {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }
}
