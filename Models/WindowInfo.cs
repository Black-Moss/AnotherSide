using AnotherSide.Native;

namespace AnotherSide.Models;

// 语言信息
public class LanguageInfo(string code)
{
    public string Code { get; } = code;

    public string DisplayName { get; } = code switch
    {
        "zh-CN" => "简体中文",
        "en-US" => "English",
        _ => code
    };
}

// 窗口吸附状态
public enum WindowSnapState
{
    Normal, // 正常状态
    Dragging, // 拖拽中
    NearEdge, // 靠近边缘（显示指示器）
    Snapped, // 已吸附（隐藏在边缘）
    PoppedOut // 已弹出（显示在屏幕边缘，等待交互）
}

// 边缘类型
public enum EdgeType
{
    None,
    Left,
    Right,
    Top,
    Bottom,
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight
}

// 窗口信息
public class WindowInfo
{
    public IntPtr Handle { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public int ProcessId { get; set; }
    public RECT Rect { get; set; }
    public bool IsVisible { get; set; }
    public bool IsMinimized { get; set; }
    public bool IsMaximized { get; set; }

    public int Left => Rect.Left;
    public int Top => Rect.Top;
    public int Right => Rect.Right;
    public int Bottom => Rect.Bottom;
    public int Width => Rect.Width;
    public int Height => Rect.Height;
}

// 窗口状态
public class WindowState(WindowInfo info)
{
    public WindowInfo Info { get; set; } = info;
    public EdgeType SnappedEdge { get; set; } = EdgeType.None;
    public bool IsHidden { get; set; }
    public DateTime NearEdgeStartTime { get; set; }
    public bool IsNearEdge { get; set; }
    public RECT OriginalRect { get; set; }
    public WindowSnapState SnapState { get; set; } = WindowSnapState.Normal;
    public RECT LastPosition { get; set; } = info.Rect;
    public DateTime LastMoveTime { get; set; } = DateTime.UtcNow;

    // 窗口开始移动时是否在边缘附近（用于区分"原本在边缘"和"主动拖到边缘"）
    public bool WasNearEdgeWhenMoveStarted { get; set; }

    // 弹出前的前台窗口（用于缩回时恢复焦点）
    public IntPtr PreviousFocusedWindow { get; set; }

    // 创建窗口状态，初始化最后位置为当前位置（避免服务启动时误判移动）

    // 重置状态到正常
    public void Reset()
    {
        SnapState = WindowSnapState.Normal;
        IsHidden = false;
        SnappedEdge = EdgeType.None;
        IsNearEdge = false;
        WasNearEdgeWhenMoveStarted = false;
    }
}

// 吸附设置
public class SnapSettings
{
    // 吸附距离（像素）
    public int SnapDistance { get; set; } = 20;

    // 吸附停留时间（毫秒）
    public int SnapDelay { get; set; } = 500;

    // 检测间隔（毫秒）
    public int CheckInterval { get; set; } = 50;

    // 弹出检测阈值（像素）- 光标距屏幕边缘多远时触发弹出
    public int PopupThreshold { get; set; } = 15;

    // 动画时长（毫秒）
    public int AnimationDurationMs { get; set; } = 200;

    // 完全隐藏窗口（SW_HIDE 替代 MoveWindow 到屏幕外）
    public bool UseHide { get; set; } = true;

    // 缩回冷却时间（毫秒）
    public int SnapBackCooldownMs { get; set; } = 500;

    // 启用的边缘
    public List<EdgeType> EnabledEdges { get; set; } = [EdgeType.Left, EdgeType.Right, EdgeType.Top, EdgeType.Bottom, EdgeType.TopLeft, EdgeType.TopRight, EdgeType.BottomLeft, EdgeType.BottomRight];

    // 白名单（为空则管理所有窗口）
    public List<string> WhiteList { get; set; } = [];

    // 黑名单
    public List<string> BlackList { get; set; } = [];

    // 开机自启动
    public bool AutoStart { get; set; }

    // 显示箭头指示器
    public bool ShowArrow { get; set; } = true;

    // 退出时恢复窗口
    public bool RestoreOnExit { get; set; } = true;
}