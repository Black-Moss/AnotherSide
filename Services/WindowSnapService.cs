using AnotherSide.Models;
using AnotherSide.Native;
using AnotherSide.Helpers;

namespace AnotherSide.Services;

/// <summary>
/// 窗口吸附服务 - 核心功能实现
/// </summary>
public class WindowSnapService : IDisposable
{
    private readonly WindowTracker _tracker;
    private readonly Dictionary<IntPtr, WindowState> _windowStates = new();
    private readonly Dictionary<IntPtr, RECT> _originalLayouts = new();
    private System.Windows.Forms.Timer _checkTimer;
    private SnapSettings _settings;
    private bool _isRunning;
    
    public bool IsRunning => _isRunning;
    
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
        if (_isRunning) return;
        
        _isRunning = true;
        _checkTimer.Start();
        RecordAllWindowLayouts();
        
        OnStatusChanged?.Invoke("监控已启动");
    }
    
    public void Stop()
    {
        _isRunning = false;
        _checkTimer.Stop();
        
        OnStatusChanged?.Invoke("监控已停止");
    }
    
    public void UpdateSettings(SnapSettings settings)
    {
        _settings = settings;
        _checkTimer.Interval = settings.CheckInterval;
    }
    
    /// <summary>
    /// 记录所有窗口的原始布局
    /// </summary>
    public void RecordAllWindowLayouts()
    {
        _originalLayouts.Clear();
        
        var windows = _tracker.GetAllWindows();
        foreach (var window in windows)
        {
            _originalLayouts[window.Handle] = window.Rect;
        }
        
        OnStatusChanged?.Invoke($"已记录 {windows.Count} 个窗口的布局");
    }
    
    /// <summary>
    /// 恢复所有窗口到原始布局
    /// </summary>
    public void RestoreAllWindows()
    {
        int restoredCount = 0;
        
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
            catch { }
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
        if (!_isRunning) return;
        
        var windows = _tracker.GetAllWindows();
        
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
    
    private void ProcessWindow(WindowInfo window)
    {
        var windowHandle = window.Handle;
        
        if (!_windowStates.TryGetValue(windowHandle, out var state))
        {
            state = new WindowState { Info = window };
            _windowStates[windowHandle] = state;
        }
        
        // 更新窗口信息
        state.Info = window;
        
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
        // 检测窗口位置是否变化
        if (!IsWindowMoving(state.Info)) return;
        state.SnapState = WindowSnapState.Dragging;
        state.LastPosition = state.Info.Rect;
        state.LastMoveTime = DateTime.Now;
    }
    
    /// <summary>
    /// 检测窗口是否靠近边缘
    /// </summary>
    private void CheckNearEdge(WindowState state)
    {
        // 检查是否停止移动
        if (!IsWindowMoving(state.Info))
        {
            // 窗口停止移动，检查是否在边缘
            var nearEdge = _tracker.GetNearEdge(state.Info.Handle, _settings.SnapDistance);
            
            if (nearEdge.HasValue)
            {
                state.SnapState = WindowSnapState.NearEdge;
                state.SnappedEdge = nearEdge.Value;
                state.NearEdgeStartTime = DateTime.Now;
            }
            else
            {
                // 不在边缘，回到正常状态
                state.SnapState = WindowSnapState.Normal;
            }
        }
        else
        {
            // 更新最后移动位置和时间
            state.LastPosition = state.Info.Rect;
            state.LastMoveTime = DateTime.Now;
        }
    }
    
    /// <summary>
    /// 检测是否满足吸附条件
    /// </summary>
    private void CheckSnap(WindowState state)
    {
        // 检查是否还在边缘
        var nearEdge = _tracker.GetNearEdge(state.Info.Handle, _settings.SnapDistance);
        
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
    
    /// <summary>
    /// 吸附窗口
    /// </summary>
    private void SnapWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;
        var screenBounds = ScreenHelper.GetScreenBounds(hWnd);
        
        // 保存原始位置
        state.OriginalRect = state.Info.Rect;
        
        int x = 0, y = 0;
        int width = state.Info.Width;
        int height = state.Info.Height;
        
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
        }
        
        User32.SetWindowPos(hWnd, User32.HWND_TOP, x, y, width, height,
            User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
        
        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;
        
        OnStatusChanged?.Invoke($"窗口已吸附到 {state.SnappedEdge} 边缘");
    }
    
    /// <summary>
    /// 检测是否需要弹出窗口
    /// </summary>
    private void CheckPopup(WindowState state)
    {
        if (!NativeMethods.GetCursorPos(out var cursorPos))
            return;
        
        var screenBounds = ScreenHelper.GetScreenBounds(state.Info.Handle);
        
        bool shouldPopup = state.SnappedEdge switch
        {
            EdgeType.Left => cursorPos.X <= 10,
            EdgeType.Right => cursorPos.X >= screenBounds.Right - 10,
            EdgeType.Top => cursorPos.Y <= 10,
            EdgeType.Bottom => cursorPos.Y >= screenBounds.Bottom - 10,
            EdgeType.TopLeft => cursorPos.X <= 10 && cursorPos.Y <= 10,
            EdgeType.TopRight => cursorPos.X >= screenBounds.Right - 10 && cursorPos.Y <= 10,
            EdgeType.BottomLeft => cursorPos.X <= 10 && cursorPos.Y >= screenBounds.Bottom - 10,
            EdgeType.BottomRight => cursorPos.X >= screenBounds.Right - 10 && cursorPos.Y >= screenBounds.Bottom - 10,
            _ => false
        };
        
        if (shouldPopup)
        {
            PopupWindow(state);
        }
    }
    
    /// <summary>
    /// 弹出窗口
    /// </summary>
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
    
    /// <summary>
    /// 检测窗口是否在移动
    /// </summary>
    private bool IsWindowMoving(WindowInfo window)
    {
        if (!_windowStates.TryGetValue(window.Handle, out var state))
            return false;
        
        var prevPos = state.LastPosition;
        bool moving = prevPos.Left != window.Left || prevPos.Top != window.Top;
        
        if (moving)
        {
            state.LastMoveTime = DateTime.Now;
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
    
    public void Dispose()
    {
        Stop();
        _checkTimer?.Dispose();
    }
}
