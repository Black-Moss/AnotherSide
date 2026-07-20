using AnotherSide.Helpers;
using AnotherSide.Models;
using AnotherSide.Native;
using Timer = System.Windows.Forms.Timer;

namespace AnotherSide.Services;

// 窗口吸附服务 - 核心功能实现
public class WindowSnapService
{
    private const int SnapBackCooldownMs = 500;
    private readonly Timer _checkTimer;
    private readonly Dictionary<IntPtr, RECT> _originalLayouts = new();

    // 冷却机制（防止快速循环）
    private readonly Dictionary<IntPtr, DateTime> _snapBackCooldowns = new();
    private readonly WindowTracker _tracker;
    private readonly Dictionary<IntPtr, WindowState> _windowStates = new();
    private bool _isDragging;

    // 鼠标状态
    private bool _isMouseDown;
    private SnapSettings _settings;
    private IntPtr _trackedWindow;
    private RECT _trackedWindowStartRect;

    public WindowSnapService(SnapSettings? settings = null)
    {
        _tracker = new WindowTracker();
        _settings = settings ?? new SnapSettings();

        _checkTimer = new Timer();
        _checkTimer.Interval = _settings.CheckInterval;
        _checkTimer.Tick += OnTimerTick;
    }

    public bool IsRunning { get; private set; }

    public event Action<string>? OnStatusChanged;
    public event Action<WindowInfo, EdgeType, WindowSnapState>? OnEdgeStateChanged;

    public void Start()
    {
        if (IsRunning) return;
        IsRunning = true;
        _checkTimer.Start();
        RecordAllWindowLayouts();
        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("monitoring_started"));
    }

    public void Stop()
    {
        IsRunning = false;
        _checkTimer.Stop();
        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("monitoring_stopped"));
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
        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("layout_recorded", windows.Count));
    }

    public void RestoreAllWindows()
    {
        var restoredCount = 0;
        foreach (var kvp in _originalLayouts)
            try
            {
                if (!User32.IsWindowVisible(kvp.Key)) continue;
                User32.ShowWindow(kvp.Key, User32.SW_RESTORE);
                User32.SetWindowPos(kvp.Key, User32.HWND_TOP,
                    kvp.Value.Left, kvp.Value.Top, kvp.Value.Width, kvp.Value.Height,
                    User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
                restoredCount++;
            }
            catch
            {
                // ignored
            }

        ResetAllStates();
        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("layout_restored", restoredCount));
    }
    
    // 只恢复被吸附的窗口（不影响用户其他窗口布局）
    public void RestoreSnappedWindows()
    {
        var restoredCount = 0;
        
        foreach (var (hWnd, state) in _windowStates)
        {
            if (state.SnapState != WindowSnapState.Snapped)
                continue;

            try
            {
                if (User32.IsWindowVisible(hWnd))
                {
                    User32.ShowWindow(hWnd, User32.SW_RESTORE);
                    User32.SetWindowPos(hWnd, User32.HWND_TOP,
                        state.OriginalRect.Left, state.OriginalRect.Top,
                        state.OriginalRect.Width, state.OriginalRect.Height,
                        User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
                    restoredCount++;
                }
            }
            catch
            {
                // ignored
            }
        }
        
        ResetAllStates();
        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("layout_restored", restoredCount));
    }
    
    private void ResetAllStates()
    {
        foreach (var state in _windowStates.Values) state.Reset();
        _windowStates.Clear();
        _snapBackCooldowns.Clear();
        _isDragging = false;
        _trackedWindow = IntPtr.Zero;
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
            OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("process_window_failed", ex.Message));
        }
    }
    
    private void UpdateMouseState()
    {
        var nowDown = (User32.GetAsyncKeyState(User32.VK_LBUTTON) & 0x8000) != 0;

        switch (nowDown)
        {
            case true when !_isMouseDown:
            {
                _trackedWindow = User32.GetForegroundWindow();
                _isDragging = false;
                if (_trackedWindow != IntPtr.Zero && User32.GetWindowRect(_trackedWindow, out var rect))
                {
                    _trackedWindowStartRect = rect;
                    OnStatusChanged?.Invoke($"[调试] 鼠标按下: 窗口={_trackedWindow}, 位置=({rect.Left},{rect.Top})");
                }
                break;
            }
            case false when _isMouseDown:
                OnStatusChanged?.Invoke("[调试] 鼠标松开");
                HandleMouseRelease();
                _isDragging = false;
                _trackedWindow = IntPtr.Zero;
                break;
        }

        _isMouseDown = nowDown;
    }


    private void UpdateTrackedWindow()
    {
        if (!_isMouseDown || _trackedWindow == IntPtr.Zero)
            return;

        if (User32.GetWindowRect(_trackedWindow, out var currentRect))
        {
            var hasMoved = currentRect.Left != _trackedWindowStartRect.Left ||
                           currentRect.Top != _trackedWindowStartRect.Top;
            if (hasMoved && !_isDragging)
            {
                _isDragging = true;
                OnStatusChanged?.Invoke($"[调试] 开始拖拽: 位置变化=({currentRect.Left},{currentRect.Top})");
            }
        }

        if (!_isDragging)
            return;

        var windowInfo = WindowTracker.GetWindowInfo(_trackedWindow);
        if (windowInfo == null) return;

        var nearEdge = WindowTracker.GetNearEdge(_trackedWindow, _settings.SnapDistance);
        OnStatusChanged?.Invoke($"[调试] 边缘检测: {nearEdge}, 窗口位置=({windowInfo.Left},{windowInfo.Top}), 吸附距离={_settings.SnapDistance}");

        // 过滤未启用的边缘
        if (nearEdge.HasValue && !_settings.EnabledEdges.Contains(nearEdge.Value))
        {
            OnStatusChanged?.Invoke($"[调试] 边缘 {nearEdge.Value} 未启用");
            nearEdge = null;
        }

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
            if (!_windowStates.TryGetValue(_trackedWindow, out var state) ||
                state.SnapState != WindowSnapState.NearEdge) return;
            state.SnapState = WindowSnapState.Normal;
            OnEdgeStateChanged?.Invoke(windowInfo, EdgeType.None, WindowSnapState.Normal);
        }
    }

    private void HandleMouseRelease()
    {
        if (_trackedWindow == IntPtr.Zero) return;

        var hasState = _windowStates.TryGetValue(_trackedWindow, out var state);
        OnStatusChanged?.Invoke($"[调试] 松开: 拖拽={_isDragging}, 有状态={hasState}, 状态={state?.SnapState}");

        OnEdgeStateChanged?.Invoke(
            hasState ? state!.Info : new WindowInfo { Handle = _trackedWindow },
            EdgeType.None, WindowSnapState.Normal);

        if (_isDragging && hasState && state!.SnapState == WindowSnapState.NearEdge)
        {
            var nearEdge = WindowTracker.GetNearEdge(_trackedWindow, _settings.SnapDistance);
            OnStatusChanged?.Invoke($"[调试] 准备吸附: 边缘={nearEdge}");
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

        foreach (var kvp in _windowStates.Where(kvp => kvp.Value.SnapState is not (WindowSnapState.Snapped or WindowSnapState.PoppedOut)))
            kvp.Value.Reset();
    }
    
    private void CheckSnappedAndPoppedWindows()
    {
        if (!NativeMethods.GetCursorPos(out var cursorPos))
            return;

        var now = DateTime.UtcNow;

        foreach (var (key, state) in _windowStates)
        {
            switch (state.SnapState)
            {
                case WindowSnapState.Snapped:
                    // 检查冷却时间
                    if (_snapBackCooldowns.TryGetValue(key, out var cooldownEnd) && now < cooldownEnd)
                        continue; // 冷却中，不弹出
                    CheckPopup(state, cursorPos);
                    break;
                case WindowSnapState.PoppedOut:
                    CheckSnapBack(state, cursorPos);
                    break;
                case WindowSnapState.Normal:
                case WindowSnapState.Dragging:
                case WindowSnapState.NearEdge:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }

    // 检测是否需要弹出
    // 关键改进：不仅检查鼠标是否在屏幕边缘，还要检查鼠标是否在窗口的范围内
    private void CheckPopup(WindowState state, NativeMethods.POINT cursorPos)
    {
        var workingArea = ScreenHelper.GetWorkingArea(state.Info.Handle);
        var threshold = _settings.PopupThreshold;

        // 使用弹出位置计算窗口范围（不是原始位置）
        var width = state.OriginalRect.Width;
        var height = state.OriginalRect.Height;
        var (popupX, popupY) = GetPopupPosition(state.Info.Handle, state.SnappedEdge, width, height);
        var windowBottom = popupY + height;
        var windowRight = popupX + width;

        // 检查鼠标是否在窗口的范围内
        var cursorInWindowRange = state.SnappedEdge switch
        {
            EdgeType.Left or EdgeType.Right =>
                cursorPos.Y >= popupY && cursorPos.Y <= windowBottom,
            EdgeType.Top or EdgeType.Bottom =>
                cursorPos.X >= popupX && cursorPos.X <= windowRight,
            EdgeType.TopLeft or EdgeType.TopRight or EdgeType.BottomLeft or EdgeType.BottomRight =>
                true, // 角落不检查范围
            _ => false
        };

        if (!cursorInWindowRange)
            return; // 鼠标不在窗口范围内，不弹出

        // 检查鼠标是否在边缘检测范围内
        var shouldPopup = state.SnappedEdge switch
        {
            EdgeType.Left => cursorPos.X <= threshold,
            EdgeType.Right => cursorPos.X >= workingArea.Right - threshold,
            EdgeType.Top => cursorPos.Y <= threshold,
            EdgeType.Bottom => cursorPos.Y >= workingArea.Bottom - threshold,
            EdgeType.TopLeft => cursorPos.X <= threshold && cursorPos.Y <= threshold,
            EdgeType.TopRight => cursorPos.X >= workingArea.Right - threshold && cursorPos.Y <= threshold,
            EdgeType.BottomLeft => cursorPos.X <= threshold && cursorPos.Y >= workingArea.Bottom - threshold,
            EdgeType.BottomRight => cursorPos.X >= workingArea.Right - threshold &&
                                    cursorPos.Y >= workingArea.Bottom - threshold,
            _ => false
        };

        if (!shouldPopup) return;
        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("debug_popup_triggered", cursorPos.X, cursorPos.Y, state.SnappedEdge, popupY, windowBottom));
        PopupWindow(state);
    }

    // 检测是否需要缩回
    private void CheckSnapBack(WindowState state, NativeMethods.POINT cursorPos)
    {
        var hWnd = state.Info.Handle;

        if (!User32.GetWindowRect(hWnd, out var rect))
            return;

        // 检查窗口是否仍在边缘位置（使用工作区域，与弹出位置一致）
        var workingArea = ScreenHelper.GetWorkingArea(hWnd);
        var stillNearEdge = state.SnappedEdge switch
        {
            EdgeType.Left => rect.Left <= workingArea.Left + 10,
            EdgeType.Right => rect.Right >= workingArea.Right - 10,
            EdgeType.Top => rect.Top <= workingArea.Top + 10,
            EdgeType.Bottom => rect.Bottom >= workingArea.Bottom - 10,
            EdgeType.TopLeft => rect.Left <= workingArea.Left + 10 || rect.Top <= workingArea.Top + 10,
            EdgeType.TopRight => rect.Right >= workingArea.Right - 10 || rect.Top <= workingArea.Top + 10,
            EdgeType.BottomLeft => rect.Left <= workingArea.Left + 10 || rect.Bottom >= workingArea.Bottom - 10,
            EdgeType.BottomRight => rect.Right >= workingArea.Right - 10 || rect.Bottom >= workingArea.Bottom - 10,
            _ => false
        };

        if (!stillNearEdge)
        {
            state.SnapState = WindowSnapState.Normal;
            state.IsHidden = false;
            state.SnappedEdge = EdgeType.None;
            return;
        }

        // 检查鼠标是否在窗口范围内或任务栏区域
        var cursorInWindow = cursorPos.X >= rect.Left && cursorPos.X <= rect.Right &&
                             cursorPos.Y >= rect.Top && cursorPos.Y <= rect.Bottom;

        // 如果鼠标不在窗口内，检查是否在任务栏区域（屏幕边缘附近）
        var cursorInTaskbarArea = false;
        if (!cursorInWindow)
            cursorInTaskbarArea = state.SnappedEdge switch
            {
                EdgeType.Left => cursorPos.X < workingArea.Left,
                EdgeType.Right => cursorPos.X > workingArea.Right,
                EdgeType.Top => cursorPos.Y < workingArea.Top,
                EdgeType.Bottom => cursorPos.Y > workingArea.Bottom,
                // 角落：检查鼠标是否在工作区域之外（任一方向）
                EdgeType.TopLeft => cursorPos.X < workingArea.Left || cursorPos.Y < workingArea.Top,
                EdgeType.TopRight => cursorPos.X > workingArea.Right || cursorPos.Y < workingArea.Top,
                EdgeType.BottomLeft => cursorPos.X < workingArea.Left || cursorPos.Y > workingArea.Bottom,
                EdgeType.BottomRight => cursorPos.X > workingArea.Right || cursorPos.Y > workingArea.Bottom,
                _ => false
            };

        if (!cursorInWindow && !cursorInTaskbarArea)
            SnapBackWindow(state);
    }

    // 吸附窗口（方案F：移到屏幕外，不用 HWND_BOTTOM）
    private void SnapWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;

        // 保存当前位置到原始布局（用于恢复）
        _originalLayouts[hWnd] = state.Info.Rect;

        var width = state.Info.Width;
        var height = state.Info.Height;

        // 移到屏幕外（不改变 z-order，不影响"显示桌面"）
        User32.MoveWindow(hWnd, -10000, state.Info.Top, width, height, true);

        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;

        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("window_snapped", state.SnappedEdge));
    }

    // 弹出窗口（方案F：从屏幕外移回来）
    private void PopupWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;

        // 先恢复窗口（处理"显示桌面"导致的最小化）
        if (User32.IsIconic(hWnd))
            User32.ShowWindow(hWnd, User32.SW_RESTORE);

        var width = state.OriginalRect.Width;
        var height = state.OriginalRect.Height;

        // 计算弹出位置（使用工作区域，考虑任务栏）
        var (x, y) = GetPopupPosition(hWnd, state.SnappedEdge, width, height);

        // 先用 TOPMOST 置顶（覆盖全屏窗口），再改为普通
        User32.SetWindowPos(hWnd, User32.HWND_TOPMOST, x, y, width, height,
            User32.SWP_NOACTIVATE | User32.SWP_SHOWWINDOW);
        User32.SetWindowPos(hWnd, User32.HWND_NOTOPMOST, x, y, width, height,
            User32.SWP_NOACTIVATE | User32.SWP_SHOWWINDOW);

        state.SnapState = WindowSnapState.PoppedOut;
        state.IsHidden = false;

        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("window_popped"));
    }

    // 计算弹出位置（使用工作区域，考虑任务栏位置）
    private static (int x, int y) GetPopupPosition(IntPtr hWnd, EdgeType edge, int width, int height)
    {
        // 使用工作区域（排除任务栏），支持侧边任务栏
        var workingArea = ScreenHelper.GetWorkingArea(hWnd);

        return edge switch
        {
            // 左侧弹出：贴着工作区域左边缘
            EdgeType.Left => (workingArea.Left, workingArea.Top + (workingArea.Height - height) / 2),
            // 右侧弹出：贴着工作区域右边缘
            EdgeType.Right => (workingArea.Right - width, workingArea.Top + (workingArea.Height - height) / 2),
            // 上侧弹出：贴着工作区域上边缘
            EdgeType.Top => (workingArea.Left + (workingArea.Width - width) / 2, workingArea.Top),
            // 下侧弹出：贴着工作区域下边缘（在任务栏上方）
            EdgeType.Bottom => (workingArea.Left + (workingArea.Width - width) / 2, workingArea.Bottom - height),
            // 角落
            EdgeType.TopLeft => (workingArea.Left, workingArea.Top),
            EdgeType.TopRight => (workingArea.Right - width, workingArea.Top),
            EdgeType.BottomLeft => (workingArea.Left, workingArea.Bottom - height),
            EdgeType.BottomRight => (workingArea.Right - width, workingArea.Bottom - height),
            _ => (0, 0)
        };
    }

    // 缩回窗口（方案F：移到屏幕外）
    private void SnapBackWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;

        var width = state.Info.Width;
        var height = state.Info.Height;

        // 移到屏幕外
        User32.MoveWindow(hWnd, -10000, state.Info.Top, width, height, true);

        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;

        // 设置冷却时间，防止快速循环
        _snapBackCooldowns[hWnd] = DateTime.UtcNow.AddMilliseconds(SnapBackCooldownMs);

        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("window_snapped_back"));
    }
    
    private static (int x, int y) GetEdgePosition(WindowState state, Rectangle screenBounds)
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

    private static (int x, int y) GetScreenEdgePosition(WindowState state, Rectangle screenBounds)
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