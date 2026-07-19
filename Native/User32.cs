using System.Runtime.InteropServices;

namespace AnotherSide.Native;

// User32.dll API 封装
public static partial class User32
{
    // 窗口样式常量
    public const int GWL_STYLE = -16;
    public const int GWL_EXSTYLE = -20;
    
    // 窗口样式
    public const uint WS_VISIBLE = 0x10000000;
    public const uint WS_CAPTION = 0x00C00000;
    public const uint WS_THICKFRAME = 0x00040000;
    public const uint WS_MINIMIZE = 0x20000000;
    public const uint WS_MAXIMIZE = 0x01000000;
    public const uint WS_POPUP = 0x80000000;
    
    // 扩展窗口样式
    public const uint WS_EX_TOOLWINDOW = 0x00000080;
    public const uint WS_EX_APPWINDOW = 0x00040000;
    
    // SetWindowPos 常量
    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_SHOWWINDOW = 0x0040;
    public const uint SWP_HIDEWINDOW = 0x0080;
    public const uint SWP_NOACTIVATE = 0x0010;
    
    // 特殊窗口句柄
    public static readonly IntPtr HWND_TOP = new IntPtr(0);
    public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    
    // ShowWindow 常量
    public const int SW_HIDE = 0;
    public const int SW_SHOWNORMAL = 1;
    public const int SW_SHOWMINIMIZED = 2;
    public const int SW_SHOWMAXIMIZED = 3;
    public const int SW_SHOWNOACTIVATE = 4;
    public const int SW_SHOW = 5;
    public const int SW_MINIMIZE = 6;
    public const int SW_SHOWMINNOACTIVE = 7;
    public const int SW_SHOWNA = 8;
    public const int SW_RESTORE = 9;
    
    // 枚举所有窗口
    [LibraryImport("user32.dll", EntryPoint = "EnumWindows", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    
    // 获取窗口矩形
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    
    // 设置窗口位置
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    
    // 移动窗口
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, [MarshalAs(UnmanagedType.Bool)] bool bRepaint);
    
    // 显示窗口
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool ShowWindow(IntPtr hWnd, int nCmdShow);
    
    // 获取窗口文本
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);
    
    // 获取窗口文本长度
    [LibraryImport("user32.dll")]
    internal static partial int GetWindowTextLengthW(IntPtr hWnd);
    
    // 获取窗口样式
    [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial IntPtr GetWindowLongPtrW(IntPtr hWnd, int nIndex);
    
    // 设置窗口样式
    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);
    
    // 判断窗口是否可见
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindowVisible(IntPtr hWnd);
    
    // 判断窗口是否最小化
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsIconic(IntPtr hWnd);
    
    // 判断窗口是否最大化
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsZoomed(IntPtr hWnd);
    
    // 获取父窗口
    [LibraryImport("user32.dll")]
    internal static partial IntPtr GetParent(IntPtr hWnd);
    
    // 获取窗口所有者
    [LibraryImport("user32.dll")]
    internal static partial IntPtr GetWindow(IntPtr hWnd, uint uCmd);
    
    // 获取前台窗口
    [LibraryImport("user32.dll")]
    internal static partial IntPtr GetForegroundWindow();
    
    // 设置前台窗口
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(IntPtr hWnd);
    
    // 获取窗口线程ID
    [LibraryImport("user32.dll")]
    public static partial uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    
    // 获取窗口类名
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);
    
    // 发送消息
    [LibraryImport("user32.dll")]
    internal static partial IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
    
    // 获取系统度量
    [LibraryImport("user32.dll")]
    internal static partial int GetSystemMetrics(int nIndex);
    
    // 获取窗口所在屏幕的工作区域
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SystemParametersInfo(uint uiAction, uint uiParam, ref RECT pvParam, uint fWinIni);
    
    public const uint SPI_GETWORKAREA = 0x0030;
    
    // 获取异步键状态（用于检测鼠标按键是否按下）
    [LibraryImport("user32.dll")]
    public static partial short GetAsyncKeyState(int vKey);
    
    // 虚拟键码
    public const int VK_LBUTTON = 0x01; // 鼠标左键
    
    // 附加/分离线程输入（用于强制切换焦点）
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool AttachThreadInput(uint idAttach, uint idAttachTo, [MarshalAs(UnmanagedType.Bool)] bool fAttach);
    
    // 获取当前线程ID
    [LibraryImport("kernel32.dll")]
    public static partial uint GetCurrentThreadId();
    
    // 模拟键盘输入（用于释放焦点）
    [LibraryImport("user32.dll")]
    public static partial void keybd_event(byte bVk, byte bScan, uint dwFlags, nuint dwExtraInfo);
    
    public const byte VK_MENU = 0x12; // Alt 键
    public const uint KEYEVENTF_KEYUP = 0x0002;
    
    // 设置焦点
    [LibraryImport("user32.dll")]
    public static partial IntPtr SetFocus(IntPtr hWnd);
    
    // 获取屏幕DC（用于直接绘制）
    [LibraryImport("user32.dll")]
    public static partial IntPtr GetDC(IntPtr hWnd);
    
    // 释放DC
    [LibraryImport("user32.dll")]
    public static partial int ReleaseDC(IntPtr hWnd, IntPtr hDC);
}

/// <summary>
/// GDI32 API 封装
/// </summary>
public static partial class Gdi32
{
    [LibraryImport("gdi32.dll")]
    public static partial IntPtr CreateCompatibleDC(IntPtr hdc);
    
    [LibraryImport("gdi32.dll")]
    public static partial IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);
    
    [LibraryImport("gdi32.dll")]
    public static partial IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
    
    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DeleteObject(IntPtr hObject);
    
    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DeleteDC(IntPtr hdc);
    
    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest, IntPtr hdcSrc, int xSrc, int ySrc, uint rop);
}

// 矩形结构
[StructLayout(LayoutKind.Sequential)]
public struct RECT
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
    
    public int Width => Right - Left;
    public int Height => Bottom - Top;
    
    public static RECT Create(int left, int top, int right, int bottom)
    {
        return new RECT { Left = left, Top = top, Right = right, Bottom = bottom };
    }
}
