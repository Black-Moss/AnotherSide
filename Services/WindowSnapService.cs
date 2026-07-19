using AnotherSide.Models;
using AnotherSide.Native;
using AnotherSide.Helpers;

namespace AnotherSide.Services;

// 窗口吸附服务 - 核心功能实现
public class WindowSnapService
{
    private readonly WindowTracker _tracker;
    private readonly Dictionary<IntPtr, WindowState> _windowStates = new();
    private readonly Dictionary<IntPtr, RECT> _originalLayouts = new();
    private readonly System.Windows.Forms.Timer _checkTimer;
    private SnapSettings _settings;

    public bool IsRunning { get; private set; }

    public event Action<string>? OnStatusChanged;
    
    public WindowSnapService(SnapSettings? settings = null)
    {
        _tracker = new WindowTracker();
        _settings = settings ?? new SnapSettings();
        
        _checkTimer = new System.Windows.Forms.Timer();
        _checkTimer.Interval = _settings.CheckInterval;
        _checkTimer.Tick += OnTimerTick;
    }
    
    public void Start()
    {
        if (IsRunning) return;
        
        IsRunning = true;
        _checkTimer.Start();
        RecordAllWindowLayouts();
        
        OnStatusChanged?.Invoke("监控已启动");
    }
    
    public void Stop()
    {
        IsRunning = false;
        _checkTimer.Stop();
        
        OnStatusChanged?.Invoke("监控已停止");
    }
    
    public void UpdateSettings(SnapSettings settings)
    {
        _settings = settings;
        _checkTimer.Interval = settings.CheckInterval;
    }
    
    // 记录所有窗口的原始布局
    public void RecordAllWindowLayouts()
    {
        _originalLayouts.Clear();
        
        var windows = WindowTracker.GetAllWindows();
        foreach (var window in windows)
        {
            _originalLayouts[window.Handle] = window.Rect;
        }
        
        OnStatusChanged?.Invoke($"已记录 {windows.Count} 个窗口的布局");
    }
    
    // 恢复所有窗口到原始布局
    public void RestoreAllWindows()
    {
        var restoredCount = 0;
        
        foreach (var kvp in _originalLayouts)
        {
            var hWnd = kvp.Key;
            var rect = kvp.Value;
            
            try
            {
                if (User32.IsWindowVisible(hWnd))
                {
                    User32.SetWindowPos(hWnd, User32.HWND_TOP,
                        rect.Left, rect.Top, rect.Width, rect.Height,
                        User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
                    restoredCount++;
                }
            }
            catch
            {
                // ignored
            }
        }
        
        foreach (var state in _windowStates.Values)
        {
            state.SnapState = WindowSnapState.Normal;
            state.IsHidden = false;
            state.SnappedEdge = EdgeType.None;
            state.IsNearEdge = false;
        }
        
        OnStatusChanged?.Invoke($"已恢复 {restoredCount} 个窗口");
    }
    
    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (!IsRunning) return;
        
        var windows = WindowTracker.GetAllWindows();
        
        foreach (var window in windows)
        {
            try
            {
                ProcessWindow(window);
            }
            catch (Exception ex)
            {
                OnStatusChanged?.Invoke($"处理窗口失败: {ex.Message}");
            }
        }
        
        CleanupWindowStates(windows);
    }
    
    private void ProcessWindow(WindowInfo info)
    {
        var infoHandle = info.Handle;
        
        if (!_windowStates.TryGetValue(infoHandle, out var state))
        {
            // 关键修复：初始化 LastPosition 为当前位置，避免服务启动时误判移动
            state = new WindowState(info);
            _windowStates[infoHandle] = state;
        }
        
        // 更新窗口信息
        state.Info = info;
        
        switch (state.SnapState)
        {
            case WindowSnapState.Normal:
                CheckDragging(state);
                break;
                
            case WindowSnapState.Dragging:
                CheckNearEdge(state);
                break;
                
            case WindowSnapState.NearEdge:
                CheckSnap(state);
                break;
                
            case WindowSnapState.Snapped:
                CheckPopup(state);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
    
    // 检测窗口是否正在被拖拽
    private void CheckDragging(WindowState state)
    {
        // 关键修复：只有当窗口正在移动，且原本不在边缘附近时，才进入拖拽状态
        // 这样可以避免：
        // 1. 服务启动时误判（因为 LastPosition 已初始化为当前位置）
        // 2. 窗口原本就在边缘附近时误触发
        if (!IsWindowMoving(state.Info))
        {
            return;
        }

        // 检查窗口原本是否在边缘附近
        var previousEdge = WindowTracker.GetNearEdge(state.Info.Handle, _settings.SnapDistance);
        var wasNearEdge = previousEdge.HasValue;
        
        if (wasNearEdge)
        {
            // 窗口原本就在边缘附近，不触发吸附流程
            // 更新位置继续跟踪
            state.LastPosition = state.Info.Rect;
            state.LastMoveTime = DateTime.UtcNow;
            state.WasNearEdgeWhenMoveStarted = true;
            return;
        }

        // 窗口正在移动且原本不在边缘，进入拖拽状态
        state.SnapState = WindowSnapState.Dragging;
        state.LastPosition = state.Info.Rect;
        state.LastMoveTime = DateTime.UtcNow;
        state.WasNearEdgeWhenMoveStarted = false;
    }
    
    // 检测窗口是否靠近边缘
    private void CheckNearEdge(WindowState state)
    {
        // 检查是否停止移动
        if (!IsWindowMoving(state.Info))
        {
            // 窗口停止移动，检查是否在边缘
            var nearEdge = WindowTracker.GetNearEdge(state.Info.Handle, _settings.SnapDistance);
            
            if (nearEdge.HasValue)
            {
                // 关键检查：只有当窗口原本不在边缘附近时，才触发吸附
                // 这确保了只有"主动拖到边缘"才会吸附，而"原本在边缘"不会
                if (!state.WasNearEdgeWhenMoveStarted)
                {
                    state.SnapState = WindowSnapState.NearEdge;
                    state.SnappedEdge = nearEdge.Value;
                    state.NearEdgeStartTime = DateTime.UtcNow;
                }
                else
                {
                    // 窗口原本就在边缘附近，回到正常状态
                    state.SnapState = WindowSnapState.Normal;
                    state.WasNearEdgeWhenMoveStarted = false;
                }
            }
            else
            {
                // 不在边缘，回到正常状态
                state.SnapState = WindowSnapState.Normal;
                state.WasNearEdgeWhenMoveStarted = false;
            }
        }
        else
        {
            // 窗口仍在移动，检查是否已移出检测范围（远离所有边缘）
            var nearEdge = WindowTracker.GetNearEdge(state.Info.Handle, _settings.SnapDistance);
            
            if (!nearEdge.HasValue)
            {
                // 窗口已移出检测范围，排除出吸附检测
                // 除非重新靠近边缘，否则不再触发吸附
                state.SnapState = WindowSnapState.Normal;
                state.WasNearEdgeWhenMoveStarted = false;
            }
            else
            {
                // 窗口仍在边缘附近，继续跟踪
                state.LastPosition = state.Info.Rect;
                state.LastMoveTime = DateTime.UtcNow;
            }
        }
    }
    
    // 检测是否满足吸附条件
    private void CheckSnap(WindowState state)
    {
        // 检查是否还在边缘
        var nearEdge = WindowTracker.GetNearEdge(state.Info.Handle, _settings.SnapDistance);
        
        if (!nearEdge.HasValue)
        {
            // 离开边缘，回到正常状态
            state.SnapState = WindowSnapState.Normal;
            state.IsNearEdge = false;
            return;
        }
        
        // 检查停留时间
        var elapsed = DateTime.Now - state.NearEdgeStartTime;
        if (elapsed.TotalMilliseconds >= _settings.SnapDelay)
        {
            // 执行吸附
            SnapWindow(state);
        }
    }
    
    // 吸附窗口
    private void SnapWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;
        var screenBounds = ScreenHelper.GetScreenBounds(hWnd);
        
        // 保存原始位置
        state.OriginalRect = state.Info.Rect;
        
        int x = 0, y = 0;
        var width = state.Info.Width;
        var height = state.Info.Height;
        
        const int revealSize = 5; // 露出的像素大小
        
        switch (state.SnappedEdge)
        {
            case EdgeType.Left:
                x = -width + revealSize;
                y = screenBounds.Top;
                height = screenBounds.Height;
                break;
                
            case EdgeType.Right:
                x = screenBounds.Right - revealSize;
                y = screenBounds.Top;
                height = screenBounds.Height;
                break;
                
            case EdgeType.Top:
                x = screenBounds.Left;
                y = -height + revealSize;
                width = screenBounds.Width;
                break;
                
            case EdgeType.Bottom:
                x = screenBounds.Left;
                y = screenBounds.Bottom - revealSize;
                width = screenBounds.Width;
                break;
                
            case EdgeType.TopLeft:
                x = -width + revealSize;
                y = -height + revealSize;
                break;
                
            case EdgeType.TopRight:
                x = screenBounds.Right - revealSize;
                y = -height + revealSize;
                break;
                
            case EdgeType.BottomLeft:
                x = -width + revealSize;
                y = screenBounds.Bottom - revealSize;
                break;
                
            case EdgeType.BottomRight:
                x = screenBounds.Right - revealSize;
                y = screenBounds.Bottom - revealSize;
                break;
            case EdgeType.None:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        
        User32.SetWindowPos(hWnd, User32.HWND_TOP, x, y, width, height,
            User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
        
        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;
        
        OnStatusChanged?.Invoke($"窗口已吸附到 {state.SnappedEdge} 边缘");
    }
    
    // 检测是否需要弹出窗口
    private void CheckPopup(WindowState state)
    {
        if (!NativeMethods.GetCursorPos(out var cursorPos))
            return;
        
        var screenBounds = ScreenHelper.GetScreenBounds(state.Info.Handle);
        
        var threshold = _settings.PopupThreshold;
        
        var shouldPopup = state.SnappedEdge switch
        {
            EdgeType.Left => cursorPos.X <= threshold,
            EdgeType.Right => cursorPos.X >= screenBounds.Right - threshold,
            EdgeType.Top => cursorPos.Y <= threshold,
            EdgeType.Bottom => cursorPos.Y >= screenBounds.Bottom - threshold,
            EdgeType.TopLeft => cursorPos.X <= threshold && cursorPos.Y <= threshold,
            EdgeType.TopRight => cursorPos.X >= screenBounds.Right - threshold && cursorPos.Y <= threshold,
            EdgeType.BottomLeft => cursorPos.X <= threshold && cursorPos.Y >= screenBounds.Bottom - threshold,
            EdgeType.BottomRight => cursorPos.X >= screenBounds.Right - threshold && cursorPos.Y >= screenBounds.Bottom - threshold,
            _ => false
        };
        
        if (shouldPopup)
        {
            PopupWindow(state);
        }
    }
    
    // 弹出窗口
    private void PopupWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;
        
        User32.SetWindowPos(hWnd, User32.HWND_TOP,
            state.OriginalRect.Left, state.OriginalRect.Top,
            state.OriginalRect.Width, state.OriginalRect.Height,
            User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
        
        state.SnapState = WindowSnapState.Normal;
        state.IsHidden = false;
        state.SnappedEdge = EdgeType.None;
        state.IsNearEdge = false;
        
        OnStatusChanged?.Invoke("窗口已弹出");
    }
    
    // 检测窗口是否被鼠标拖动
    // 关键改进：只有鼠标左键按下 + 窗口位置变化才算拖动
    // 这避免了程序自动移动窗口（如最大化、动画等）被误判为拖动
    private bool IsWindowMoving(WindowInfo window)
    {
        if (!_windowStates.TryGetValue(window.Handle, out var state))
            return false;
        
        // 检查鼠标左键是否按下
        var isLeftButtonDown = (User32.GetAsyncKeyState(User32.VK_LBUTTON) & 0x8000) != 0;
        if (!isLeftButtonDown)
            return false;
        
        var prevPos = state.LastPosition;
        var moving = prevPos.Left != window.Left || prevPos.Top != window.Top;
        
        if (moving)
        {
            state.LastMoveTime = DateTime.UtcNow;
        }
        
        return moving;
    }
    
    private void CleanupWindowStates(List<WindowInfo> currentWindows)
    {
        var currentHandles = new HashSet<IntPtr>(currentWindows.Select(w => w.Handle));
        var toRemove = _windowStates.Keys.Where(h => !currentHandles.Contains(h)).ToList();
        
        foreach (var handle in toRemove)
        {
            _windowStates.Remove(handle);
        }
    }
}
