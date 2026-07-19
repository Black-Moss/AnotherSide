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

    // 鼠标状态
    private bool _isMouseDown;
    private IntPtr _trackedWindow;
    private RECT _trackedWindowStartRect;
    private bool _isDragging;
    
    // 冷却机制（防止快速循环）
    private readonly Dictionary<IntPtr, DateTime> _snapBackCooldowns = new();
    private const int SnapBackCooldownMs = 500;

    public bool IsRunning { get; private set; }

    public event Action<string>? OnStatusChanged;
    public event Action<WindowInfo, EdgeType, WindowSnapState>? OnEdgeStateChanged;
    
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
    
    public void RecordAllWindowLayouts()
    {
        _originalLayouts.Clear();
        var windows = WindowTracker.GetAllWindows();
        foreach (var window in windows)
            _originalLayouts[window.Handle] = window.Rect;
        OnStatusChanged?.Invoke($"已记录 {windows.Count} 个窗口的布局");
    }
    
    public void RestoreAllWindows()
    {
        var restoredCount = 0;
        foreach (var kvp in _originalLayouts)
        {
            try
            {
                if (User32.IsWindowVisible(kvp.Key))
                {
                    User32.ShowWindow(kvp.Key, User32.SW_RESTORE);
                    User32.SetWindowPos(kvp.Key, User32.HWND_TOP,
                        kvp.Value.Left, kvp.Value.Top, kvp.Value.Width, kvp.Value.Height,
                        User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
                    restoredCount++;
                }
            }
            catch { }
        }
        foreach (var state in _windowStates.Values) state.Reset();
        _windowStates.Clear();
        _snapBackCooldowns.Clear();
        _isDragging = false;
        _trackedWindow = IntPtr.Zero;
        OnStatusChanged?.Invoke($"已恢复 {restoredCount} 个窗口");
    }
    
    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (!IsRunning) return;
        try
        {
            UpdateMouseState();
            UpdateTrackedWindow();
            CheckSnappedAndPoppedWindows();
            CleanupWindowStates();
        }
        catch (Exception ex)
        {
            OnStatusChanged?.Invoke($"处理失败: {ex.Message}");
        }
    }
    
    // ========== 鼠标状态 ==========
    
    private void UpdateMouseState()
    {
        bool nowDown = (User32.GetAsyncKeyState(User32.VK_LBUTTON) & 0x8000) != 0;
        
        if (nowDown && !_isMouseDown)
        {
            _trackedWindow = User32.GetForegroundWindow();
            _isDragging = false;
            if (_trackedWindow != IntPtr.Zero && User32.GetWindowRect(_trackedWindow, out var rect))
                _trackedWindowStartRect = rect;
        }
        else if (!nowDown && _isMouseDown)
        {
            HandleMouseRelease();
            _isDragging = false;
            _trackedWindow = IntPtr.Zero;
        }
        
        _isMouseDown = nowDown;
    }
    
    // ========== 拖拽检测 ==========
    
    private void UpdateTrackedWindow()
    {
        if (!_isMouseDown || _trackedWindow == IntPtr.Zero)
            return;
        
        if (User32.GetWindowRect(_trackedWindow, out var currentRect))
        {
            bool hasMoved = currentRect.Left != _trackedWindowStartRect.Left ||
                            currentRect.Top != _trackedWindowStartRect.Top;
            if (hasMoved) _isDragging = true;
        }
        
        if (!_isDragging)
            return;
        
        var windowInfo = WindowTracker.GetWindowInfo(_trackedWindow);
        if (windowInfo == null) return;
        
        var nearEdge = WindowTracker.GetNearEdge(_trackedWindow, _settings.SnapDistance);
        
        if (nearEdge.HasValue)
        {
            if (!_windowStates.TryGetValue(_trackedWindow, out var state))
            {
                state = new WindowState(windowInfo);
                _windowStates[_trackedWindow] = state;
            }
            state.Info = windowInfo;
            state.SnapState = WindowSnapState.NearEdge;
            state.SnappedEdge = nearEdge.Value;
            state.OriginalRect = _trackedWindowStartRect;
            OnEdgeStateChanged?.Invoke(windowInfo, nearEdge.Value, WindowSnapState.NearEdge);
        }
        else
        {
            if (_windowStates.TryGetValue(_trackedWindow, out var state) && state.SnapState == WindowSnapState.NearEdge)
            {
                state.SnapState = WindowSnapState.Normal;
                OnEdgeStateChanged?.Invoke(windowInfo, EdgeType.None, WindowSnapState.Normal);
            }
        }
    }
    
    private void HandleMouseRelease()
    {
        if (_trackedWindow == IntPtr.Zero) return;
        
        OnEdgeStateChanged?.Invoke(
            _windowStates.TryGetValue(_trackedWindow, out var s) ? s.Info : new WindowInfo { Handle = _trackedWindow },
            EdgeType.None, WindowSnapState.Normal);
        
        if (_isDragging &&
            _windowStates.TryGetValue(_trackedWindow, out var state) &&
            state.SnapState == WindowSnapState.NearEdge)
        {
            var nearEdge = WindowTracker.GetNearEdge(_trackedWindow, _settings.SnapDistance);
            if (nearEdge.HasValue)
            {
                state.SnappedEdge = nearEdge.Value;
                SnapWindow(state);
            }
            else
            {
                state.Reset();
            }
        }
        
        foreach (var kvp in _windowStates)
        {
            if (kvp.Value.SnapState is not (WindowSnapState.Snapped or WindowSnapState.PoppedOut))
                kvp.Value.Reset();
        }
    }
    
    // ========== 吸附/弹出/缩回 ==========
    
    private void CheckSnappedAndPoppedWindows()
    {
        if (!NativeMethods.GetCursorPos(out var cursorPos))
            return;
        
        var now = DateTime.UtcNow;
        
        foreach (var kvp in _windowStates)
        {
            var state = kvp.Value;
            
            switch (state.SnapState)
            {
                case WindowSnapState.Snapped:
                    // 检查冷却时间
                    if (_snapBackCooldowns.TryGetValue(kvp.Key, out var cooldownEnd) && now < cooldownEnd)
                        continue; // 冷却中，不弹出
                    CheckPopup(state, cursorPos);
                    break;
                case WindowSnapState.PoppedOut:
                    CheckSnapBack(state, cursorPos);
                    break;
            }
        }
    }
    
    // 检测是否需要弹出
    // 关键改进：不仅检查鼠标是否在屏幕边缘，还要检查鼠标是否在窗口的范围内
    private void CheckPopup(WindowState state, NativeMethods.POINT cursorPos)
    {
        var screenBounds = ScreenHelper.GetScreenBounds(state.Info.Handle);
        var threshold = _settings.PopupThreshold;
        
        // 缓存窗口的位置信息（OriginalRect 记录了吸附前的窗口位置）
        var windowTop = state.OriginalRect.Top;
        var windowBottom = state.OriginalRect.Top + state.OriginalRect.Height;
        var windowLeft = state.OriginalRect.Left;
        var windowRight = state.OriginalRect.Left + state.OriginalRect.Width;
        
        // 检查鼠标是否在窗口的范围内
        bool cursorInWindowRange = state.SnappedEdge switch
        {
            EdgeType.Left or EdgeType.Right =>
                cursorPos.Y >= windowTop && cursorPos.Y <= windowBottom,
            EdgeType.Top or EdgeType.Bottom =>
                cursorPos.X >= windowLeft && cursorPos.X <= windowRight,
            EdgeType.TopLeft or EdgeType.TopRight or EdgeType.BottomLeft or EdgeType.BottomRight =>
                true, // 角落不检查范围
            _ => false
        };
        
        if (!cursorInWindowRange)
            return; // 鼠标不在窗口范围内，不弹出
        
        // 检查鼠标是否在边缘检测范围内
        bool shouldPopup = state.SnappedEdge switch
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
            OnStatusChanged?.Invoke($"[调试] 弹出触发: 鼠标({cursorPos.X},{cursorPos.Y}) 边缘({state.SnappedEdge}) 范围({windowTop}-{windowBottom})");
            PopupWindow(state);
        }
    }
    
    // 检测是否需要缩回
    private void CheckSnapBack(WindowState state, NativeMethods.POINT cursorPos)
    {
        var hWnd = state.Info.Handle;
        
        if (!User32.GetWindowRect(hWnd, out var rect))
            return;
        
        bool cursorInWindow = cursorPos.X >= rect.Left && cursorPos.X <= rect.Right &&
                              cursorPos.Y >= rect.Top && cursorPos.Y <= rect.Bottom;
        
        if (!cursorInWindow)
            SnapBackWindow(state);
    }
    
    // 吸附窗口
    private void SnapWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;
        var screenBounds = ScreenHelper.GetScreenBounds(hWnd);
        
        // 保存当前位置到原始布局（用于恢复）
        _originalLayouts[hWnd] = state.Info.Rect;
        
        var (x, y) = GetEdgePosition(state, screenBounds);
        var width = state.Info.Width;
        var height = state.Info.Height;
        
        User32.SetWindowPos(hWnd, User32.HWND_BOTTOM, x, y, width, height, User32.SWP_NOACTIVATE);
        
        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;
        
        OnStatusChanged?.Invoke($"窗口已吸附到 {state.SnappedEdge} 边缘");
    }
    
    // 弹出窗口
    private void PopupWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;
        var screenBounds = ScreenHelper.GetScreenBounds(hWnd);
        
        var (x, y) = GetScreenEdgePosition(state, screenBounds);
        var width = state.OriginalRect.Width;
        var height = state.OriginalRect.Height;
        
        // 先用 TOPMOST 置顶（覆盖全屏窗口），然后改为普通置顶
        User32.SetWindowPos(hWnd, User32.HWND_TOPMOST, x, y, width, height,
            User32.SWP_NOACTIVATE | User32.SWP_SHOWWINDOW);
        User32.SetWindowPos(hWnd, User32.HWND_NOTOPMOST, x, y, width, height,
            User32.SWP_NOACTIVATE | User32.SWP_SHOWWINDOW);
        
        state.SnapState = WindowSnapState.PoppedOut;
        state.IsHidden = false;
        
        OnStatusChanged?.Invoke("窗口已弹出");
    }
    
    // 缩回窗口
    private void SnapBackWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;
        var screenBounds = ScreenHelper.GetScreenBounds(hWnd);
        
        var (x, y) = GetEdgePosition(state, screenBounds);
        var width = state.Info.Width;
        var height = state.Info.Height;
        
        User32.SetWindowPos(hWnd, User32.HWND_BOTTOM, x, y, width, height, User32.SWP_NOACTIVATE);
        
        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;
        
        // 设置冷却时间，防止快速循环
        _snapBackCooldowns[hWnd] = DateTime.UtcNow.AddMilliseconds(SnapBackCooldownMs);
        
        OnStatusChanged?.Invoke("窗口已缩回");
    }
    
    // ========== 位置计算 ==========
    
    private (int x, int y) GetEdgePosition(WindowState state, Rectangle screenBounds)
    {
        const int reveal = 5;
        var w = state.Info.Width;
        var h = state.Info.Height;
        
        return state.SnappedEdge switch
        {
            EdgeType.Left => (-w + reveal, state.Info.Top),
            EdgeType.Right => (screenBounds.Right - reveal, state.Info.Top),
            EdgeType.Top => (state.Info.Left, -h + reveal),
            EdgeType.Bottom => (state.Info.Left, screenBounds.Bottom - reveal),
            EdgeType.TopLeft => (-w + reveal, -h + reveal),
            EdgeType.TopRight => (screenBounds.Right - reveal, -h + reveal),
            EdgeType.BottomLeft => (-w + reveal, screenBounds.Bottom - reveal),
            EdgeType.BottomRight => (screenBounds.Right - reveal, screenBounds.Bottom - reveal),
            _ => (0, 0)
        };
    }
    
    private (int x, int y) GetScreenEdgePosition(WindowState state, Rectangle screenBounds)
    {
        var w = state.OriginalRect.Width;
        var h = state.OriginalRect.Height;
        
        return state.SnappedEdge switch
        {
            EdgeType.Left => (screenBounds.Left, state.OriginalRect.Top),
            EdgeType.Right => (screenBounds.Right - w, state.OriginalRect.Top),
            EdgeType.Top => (state.OriginalRect.Left, screenBounds.Top),
            EdgeType.Bottom => (state.OriginalRect.Left, screenBounds.Bottom - h),
            EdgeType.TopLeft => (screenBounds.Left, screenBounds.Top),
            EdgeType.TopRight => (screenBounds.Right - w, screenBounds.Top),
            EdgeType.BottomLeft => (screenBounds.Left, screenBounds.Bottom - h),
            EdgeType.BottomRight => (screenBounds.Right - w, screenBounds.Bottom - h),
            _ => (0, 0)
        };
    }
    
    // ========== 清理 ==========
    
    private void CleanupWindowStates()
    {
        var windows = WindowTracker.GetAllWindows();
        var currentHandles = new HashSet<IntPtr>(windows.Select(w => w.Handle));
        var toRemove = _windowStates.Keys
            .Where(h => !currentHandles.Contains(h) && _windowStates[h].SnapState != WindowSnapState.Snapped)
            .ToList();
        foreach (var handle in toRemove)
        {
            _windowStates.Remove(handle);
            _snapBackCooldowns.Remove(handle);
        }
    }
}
