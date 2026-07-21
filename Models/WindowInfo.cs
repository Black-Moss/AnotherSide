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

// 吸附设置（按分类组织为嵌套字典）
public class SnapSettings
{
    /// <summary>基本设置</summary>
    public BaseSettings Base { get; set; } = new();

    /// <summary>边缘设置</summary>
    public EdgeSettings Edges { get; set; } = new();

    /// <summary>显示参数</summary>
    public DisplaySettings Display { get; set; } = new();

    /// <summary>黑白名单</summary>
    public FilterSettings Filter { get; set; } = new();

    /// <summary>自定义设置</summary>
    public CustomSettings Custom { get; set; } = new();

    /// <summary>获取指定边缘是否启用</summary>
    public bool IsEdgeEnabled(EdgeType edge)
    {
        return Edges.IsEdgeEnabled(edge);
    }

    /// <summary>设置指定边缘的启用状态</summary>
    public void SetEdgeEnabled(EdgeType edge, bool enabled)
    {
        Edges.SetEdgeEnabled(edge, enabled);
    }
}

/// <summary>基本设置</summary>
public class BaseSettings
{
    /// <summary>吸附距离（像素）</summary>
    public int SnapDistance { get; set; } = 20;

    /// <summary>检测间隔（毫秒）</summary>
    public int CheckInterval { get; set; } = 50;

    /// <summary>弹出检测阈值（像素）</summary>
    public int PopupThreshold { get; set; } = 15;

    /// <summary>开机自启动</summary>
    public bool AutoStart { get; set; }

    /// <summary>显示箭头指示器</summary>
    public bool ShowArrow { get; set; } = true;

    /// <summary>退出时恢复窗口</summary>
    public bool RestoreOnExit { get; set; } = true;

    /// <summary>启动时自动开始监控</summary>
    public bool AutoMonitorOnStart { get; set; } = true;

    /// <summary>启动时不显示设置窗口（直接最小化到托盘）</summary>
    public bool HideSettingsOnStart { get; set; }

    /// <summary>缩回宽限范围（像素）：鼠标在窗口外多远内不触发缩回</summary>
    public int SnapTolerancePx { get; set; } = 50;

    /// <summary>弹出宽限时间（毫秒）：弹出后多久内不触发缩回</summary>
    public int SnapToleranceMs { get; set; } = 200;

    /// <summary>恢复默认时显示警告</summary>
    public bool ShowResetWarnings { get; set; } = true;
}

/// <summary>边缘设置</summary>
public class EdgeSettings
{
    /// <summary>启用的边缘</summary>
    public Dictionary<string, bool> Enabled { get; set; } = new()
    {
        ["left"] = true,
        ["right"] = true,
        ["top"] = true,
        ["bottom"] = true,
        ["top_left"] = true,
        ["top_right"] = true,
        ["bottom_left"] = true,
        ["bottom_right"] = true
    };

    /// <summary>获取指定边缘是否启用</summary>
    public bool IsEdgeEnabled(EdgeType edge)
    {
        var key = edge switch
        {
            EdgeType.Left => "left",
            EdgeType.Right => "right",
            EdgeType.Top => "top",
            EdgeType.Bottom => "bottom",
            EdgeType.TopLeft => "top_left",
            EdgeType.TopRight => "top_right",
            EdgeType.BottomLeft => "bottom_left",
            EdgeType.BottomRight => "bottom_right",
            _ => ""
        };
        return key != "" && Enabled.TryGetValue(key, out var enabled) && enabled;
    }

    /// <summary>设置指定边缘的启用状态</summary>
    public void SetEdgeEnabled(EdgeType edge, bool enabled)
    {
        var key = edge switch
        {
            EdgeType.Left => "left",
            EdgeType.Right => "right",
            EdgeType.Top => "top",
            EdgeType.Bottom => "bottom",
            EdgeType.TopLeft => "top_left",
            EdgeType.TopRight => "top_right",
            EdgeType.BottomLeft => "bottom_left",
            EdgeType.BottomRight => "bottom_right",
            _ => ""
        };
        if (key != "")
            Enabled[key] = enabled;
    }
}

/// <summary>显示参数</summary>
public class DisplaySettings
{
    /// <summary>动画时长（毫秒）</summary>
    public int AnimationDurationMs { get; set; } = 200;

    /// <summary>缩回冷却时间（毫秒）</summary>
    public int SnapBackCooldownMs { get; set; } = 500;

    /// <summary>完全隐藏窗口（SW_HIDE）</summary>
    public bool UseHide { get; set; } = true;
}

/// <summary>过滤设置（标题过滤 + 应用过滤）</summary>
public class FilterSettings
{
    /// <summary>标题白名单（为空则不过滤）</summary>
    public List<string> TitleWhiteList { get; set; } = [];

    /// <summary>标题黑名单</summary>
    public List<string> TitleBlackList { get; set; } = [];

    /// <summary>应用白名单（.exe 名称，如 "notepad.exe"，为空则不过滤）</summary>
    public List<string> AppWhiteList { get; set; } = [];

    /// <summary>应用黑名单（.exe 名称）</summary>
    public List<string> AppBlackList { get; set; } = [];
}

/// <summary>自定义设置（可扩展）</summary>
public class CustomSettings
{
    /// <summary>箭头图片设置</summary>
    public ArrowSettings Arrow { get; set; } = new();
}

/// <summary>箭头图片设置</summary>
public class ArrowSettings
{
    /// <summary>图片模式：none（无图片）/ single（单张旋转）/ per_direction（8方向独立）</summary>
    public string ImageMode { get; set; } = "single";

    /// <summary>单张图片路径</summary>
    public string SingleImagePath { get; set; } = "arrow.png";

    /// <summary>图片大小（像素）</summary>
    public int ImageSize { get; set; } = 64;

    /// <summary>8方向独立图片路径</summary>
    public Dictionary<string, string> DirectionImages { get; set; } = new();
}