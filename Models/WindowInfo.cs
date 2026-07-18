using AnotherSide.Native;

namespace AnotherSide.Models;

/// <summary>
/// 语言信息
/// </summary>
public class LanguageInfo
{
    public string Code { get; }
    public string DisplayName { get; }
    
    public LanguageInfo(string code)
    {
        Code = code;
        DisplayName = code switch
        {
            "zh-CN" => "简体中文",
            "en-US" => "English",
            _ => code
        };
    }
}

/// <summary>
/// 窗口吸附状态
/// </summary>
public enum WindowSnapState
{
    /// <summary>正常状态</summary>
    Normal,
    /// <summary>正在拖拽</summary>
    Dragging,
    /// <summary>靠近边缘，等待吸附</summary>
    NearEdge,
    /// <summary>已吸附隐藏</summary>
    Snapped
}

/// <summary>
/// 边缘类型
/// </summary>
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

/// <summary>
/// 窗口信息
/// </summary>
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

/// <summary>
/// 窗口状态
/// </summary>
public class WindowState
{
    public WindowInfo Info { get; set; } = new();
    public EdgeType SnappedEdge { get; set; } = EdgeType.None;
    public bool IsHidden { get; set; }
    public DateTime NearEdgeStartTime { get; set; }
    public bool IsNearEdge { get; set; }
    public RECT OriginalRect { get; set; }
    public WindowSnapState SnapState { get; set; } = WindowSnapState.Normal;
    public RECT LastPosition { get; set; }
    public DateTime LastMoveTime { get; set; }
}

/// <summary>
/// 吸附设置
/// </summary>
public class SnapSettings
{
    /// <summary>
    /// 吸附距离（像素）
    /// </summary>
    public int SnapDistance { get; set; } = 20;
    
    /// <summary>
    /// 吸附停留时间（毫秒）
    /// </summary>
    public int SnapDelay { get; set; } = 500;
    
    /// <summary>
    /// 检测间隔（毫秒）
    /// </summary>
    public int CheckInterval { get; set; } = 50;
    
    /// <summary>
    /// 启用的边缘
    /// </summary>
    public List<EdgeType> EnabledEdges { get; set; } = new()
    {
        EdgeType.Left, EdgeType.Right, EdgeType.Top, EdgeType.Bottom
    };
    
    /// <summary>
    /// 白名单（为空则管理所有窗口）
    /// </summary>
    public List<string> WhiteList { get; set; } = new();
    
    /// <summary>
    /// 黑名单
    /// </summary>
    public List<string> BlackList { get; set; } = new();
    
    /// <summary>
    /// 开机自启动
    /// </summary>
    public bool AutoStart { get; set; }
    
    /// <summary>
    /// 显示动画
    /// </summary>
    public bool ShowAnimation { get; set; } = true;
    
    /// <summary>
    /// 吸附到任务栏时最小化
    /// </summary>
    public bool MinimizeToTaskbar { get; set; } = true;
}
