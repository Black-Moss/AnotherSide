using AnotherSide.Helpers;
using AnotherSide.Models;
using AnotherSide.Native;
using Timer = System.Windows.Forms.Timer;

namespace AnotherSide.Services;

// 窗口吸附服务 - 核心功能实现
public class WindowSnapService
{
    private readonly Timer _checkTimer;
    private readonly Dictionary<IntPtr, RECT> _originalLayouts = new();
    private readonly WindowAnimator _animator = new();

    // 冷却机制（防止快速循环）
    private readonly Dictionary<IntPtr, DateTime> _snapBackCooldowns = new();
    // 弹出后冷却（防止弹出后立即缩回，如显示桌面场景）
    private readonly Dictionary<IntPtr, DateTime> _popupCooldowns = new();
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
        _checkTimer.Interval = _settings.Base.CheckInterval;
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
        _checkTimer.Interval = settings.Base.CheckInterval;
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
                // 先显示窗口（处理 SW_HIDE 隐藏的窗口）
                User32.ShowWindow(kvp.Key, User32.SW_SHOW);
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
        WatchdogHelper.ClearAllRecords();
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
                // 先显示窗口（处理 SW_HIDE 隐藏的窗口）
                User32.ShowWindow(hWnd, User32.SW_SHOW);
                User32.SetWindowPos(hWnd, User32.HWND_TOP,
                    state.OriginalRect.Left, state.OriginalRect.Top,
                    state.OriginalRect.Width, state.OriginalRect.Height,
                    User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
                restoredCount++;
            }
            catch
            {
                // ignored
            }
        }
        
        ResetAllStates();
        WatchdogHelper.ClearAllRecords();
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

        // 检查窗口是否被过滤器允许（白名单/黑名单）
        if (!WindowTracker.IsWindowAllowed(_trackedWindow, _settings.Filter))
        {
            OnStatusChanged?.Invoke($"[调试] 窗口被过滤: {windowInfo.Title}");
            return;
        }

        var nearEdge = WindowTracker.GetNearEdge(_trackedWindow, _settings.Base.SnapDistance);
        OnStatusChanged?.Invoke($"[调试] 边缘检测: {nearEdge}, 窗口位置=({windowInfo.Left},{windowInfo.Top}), 吸附距离={_settings.Base.SnapDistance}");

        // 过滤未启用的边缘
        if (nearEdge.HasValue && !_settings.IsEdgeEnabled(nearEdge.Value))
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
            var nearEdge = WindowTracker.GetNearEdge(_trackedWindow, _settings.Base.SnapDistance);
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
                    // 弹出后冷却期间不检查缩回（给用户时间将鼠标移到窗口上）
                    if (_popupCooldowns.TryGetValue(key, out var popupCooldownEnd) && now < popupCooldownEnd)
                        continue;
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
        var threshold = _settings.Base.PopupThreshold;

        // 使用弹出位置计算窗口范围（不是原始位置）
        var width = state.OriginalRect.Width;
        var height = state.OriginalRect.Height;
        var (popupX, popupY) = GetPopupPosition(state.Info.Handle, state.SnappedEdge, width, height, state.OriginalRect);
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

        // 检查鼠标是否在窗口范围内（含宽限范围，方便调整窗口大小）
        var tolerance = _settings.Base.SnapTolerancePx;
        var cursorInWindow = cursorPos.X >= rect.Left - tolerance && cursorPos.X <= rect.Right + tolerance &&
                             cursorPos.Y >= rect.Top - tolerance && cursorPos.Y <= rect.Bottom + tolerance;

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

    // 吸附窗口（方案E：使用 SW_HIDE 完全隐藏窗口）
    private void SnapWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;

        // 保存当前位置到原始布局（用于恢复）
        _originalLayouts[hWnd] = state.Info.Rect;

        // 保存吸附时的位置（用于弹出时保持原始位置）
        state.OriginalRect = state.Info.Rect;

        // 根据设置选择隐藏方式
        if (_settings.Display.UseHide)
        {
            // 方案E：完全隐藏窗口（不在任务栏显示，不占用渲染资源）
            User32.ShowWindow(hWnd, User32.SW_HIDE);
        }
        else
        {
            // 方案F：移到屏幕外（窗口仍可见但被遮挡）
            User32.MoveWindow(hWnd, -10000, state.Info.Top, state.Info.Width, state.Info.Height, true);
        }

        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;

        // 持久化吸附状态到文件（供守护进程在主程序异常退出时恢复窗口）
        try
        {
            var processName = "";
            try { processName = System.Diagnostics.Process.GetProcessById(state.Info.ProcessId).ProcessName; }
            catch { /* 进程可能已退出 */ }
            WatchdogHelper.RecordSnappedWindow(hWnd, state.OriginalRect, state.Info.Title, processName);
        }
        catch
        {
            // 记录失败不影响主程序
        }

        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("window_snapped", state.SnappedEdge));
    }

    // 弹出窗口（方案E：显示窗口 + 从屏幕外滑入动画）
    private void PopupWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;

        // 先显示窗口（如果被 SW_HIDE 隐藏）
        if (!User32.IsWindowVisible(hWnd))
            User32.ShowWindow(hWnd, User32.SW_SHOW);

        // 处理"显示桌面"导致的最小化
        if (User32.IsIconic(hWnd))
            User32.ShowWindow(hWnd, User32.SW_RESTORE);

        var width = state.OriginalRect.Width;
        var height = state.OriginalRect.Height;

        // 计算弹出位置（使用工作区域，考虑任务栏）
        var (x, y) = GetPopupPosition(hWnd, state.SnappedEdge, width, height, state.OriginalRect);

        state.SnapState = WindowSnapState.PoppedOut;
        state.IsHidden = false;

        // 弹出后冷却（防止显示桌面等场景下立即被缩回）
        _popupCooldowns[hWnd] = DateTime.UtcNow.AddMilliseconds(_settings.Display.AnimationDurationMs + _settings.Base.SnapToleranceMs);

        // 计算动画起始位置（屏幕边缘外）
        var (startX, startY) = GetAnimationStartPosition(state.SnappedEdge, width, height, x, y);

        // 保存当前前台窗口（用于缩回时恢复焦点）
        state.PreviousFocusedWindow = User32.GetForegroundWindow();

        // 动画开始前立即切换焦点（与动画同时进行，避免视觉卡顿）
        // 如果用户正在拖拽窗口，跳过焦点切换（避免回弹）
        if (!(_isDragging && _trackedWindow == hWnd))
            FocusHelper.BringToFront(hWnd);

        // 动画弹出（指定起始位置，避免 GetWindowRect 时机问题）
        _animator.Animate(hWnd, startX, startY, width, height, x, y, width, height, _settings.Display.AnimationDurationMs, () =>
        {
            // 如果用户正在拖拽窗口，跳过置顶操作（避免回弹）
            if (_isDragging && _trackedWindow == hWnd)
                return;

            // 动画完成后调整Z序（不移动位置，避免回弹）
            User32.SetWindowPos(hWnd, User32.HWND_TOPMOST, 0, 0, 0, 0,
                User32.SWP_NOMOVE | User32.SWP_NOSIZE | User32.SWP_NOACTIVATE | User32.SWP_SHOWWINDOW);
            User32.SetWindowPos(hWnd, User32.HWND_NOTOPMOST, 0, 0, 0, 0,
                User32.SWP_NOMOVE | User32.SWP_NOSIZE | User32.SWP_NOACTIVATE | User32.SWP_SHOWWINDOW);
        });

        OnStatusChanged?.Invoke(LocalizationService.Instance.GetString("window_popped"));
    }
    
    // 计算动画起始位置（屏幕边缘外）
    private static (int x, int y) GetAnimationStartPosition(EdgeType edge, int width, int height, int targetX, int targetY)
    {
        return edge switch
        {
            EdgeType.Left => (targetX - width, targetY),
            EdgeType.Right => (targetX + width, targetY),
            EdgeType.Top => (targetX, targetY - height),
            EdgeType.Bottom => (targetX, targetY + height),
            EdgeType.TopLeft => (targetX - width, targetY - height),
            EdgeType.TopRight => (targetX + width, targetY - height),
            EdgeType.BottomLeft => (targetX - width, targetY + height),
            EdgeType.BottomRight => (targetX + width, targetY + height),
            _ => (targetX, targetY)
        };
    }

    // 计算弹出位置（使用工作区域，考虑任务栏位置，保留窗口原始位置）
    private static (int x, int y) GetPopupPosition(IntPtr hWnd, EdgeType edge, int width, int height, RECT originalRect)
    {
        // 使用工作区域（排除任务栏），支持侧边任务栏
        var workingArea = ScreenHelper.GetWorkingArea(hWnd);

        return edge switch
        {
            // 左侧弹出：贴着工作区域左边缘，保留原始Y位置（限制在工作区域内）
            EdgeType.Left => (workingArea.Left, Math.Clamp(originalRect.Top, workingArea.Top, workingArea.Bottom - height)),
            // 右侧弹出：贴着工作区域右边缘，保留原始Y位置
            EdgeType.Right => (workingArea.Right - width, Math.Clamp(originalRect.Top, workingArea.Top, workingArea.Bottom - height)),
            // 上侧弹出：贴着工作区域上边缘，保留原始X位置
            EdgeType.Top => (Math.Clamp(originalRect.Left, workingArea.Left, workingArea.Right - width), workingArea.Top),
            // 下侧弹出：贴着工作区域下边缘，保留原始X位置
            EdgeType.Bottom => (Math.Clamp(originalRect.Left, workingArea.Left, workingArea.Right - width), workingArea.Bottom - height),
            // 角落：直接贴着工作区域角落（不留间隙，避免闪烁）
            EdgeType.TopLeft => (workingArea.Left, workingArea.Top),
            EdgeType.TopRight => (workingArea.Right - width, workingArea.Top),
            EdgeType.BottomLeft => (workingArea.Left, workingArea.Bottom - height),
            EdgeType.BottomRight => (workingArea.Right - width, workingArea.Bottom - height),
            _ => (0, 0)
        };
    }

    // 缩回窗口（方案F：动画移到刚出屏幕的位置，完成后移到远处）
    private void SnapBackWindow(WindowState state)
    {
        var hWnd = state.Info.Handle;
        var width = state.OriginalRect.Width;
        var height = state.OriginalRect.Height;

        // 计算弹出位置作为动画起始位置
        var (popupX, popupY) = GetPopupPosition(hWnd, state.SnappedEdge, width, height, state.OriginalRect);

        // 计算动画结束位置（刚好出屏幕，与弹出动画的起始位置对称）
        var (endX, endY) = GetAnimationStartPosition(state.SnappedEdge, width, height, popupX, popupY);

        // 先设置状态，防止重复触发
        state.SnapState = WindowSnapState.Snapped;
        state.IsHidden = true;

        // 设置冷却时间，防止快速循环
        _snapBackCooldowns[hWnd] = DateTime.UtcNow.AddMilliseconds(_settings.Display.SnapBackCooldownMs);

        // 动画缩回：从弹出位置到刚出屏幕（用户可见的动画）
        // 动画完成后，再移到远处隐藏
        var previousHwnd = state.PreviousFocusedWindow;

        // 只在弹出窗口仍然是前台窗口时才恢复焦点
        // 如果用户已切换到其他窗口（如新打开的窗口C），不干扰当前焦点
        var currentForeground = User32.GetForegroundWindow();
        if (currentForeground == hWnd)
            FocusHelper.BringToFront(previousHwnd);

        _animator.Animate(hWnd, popupX, popupY, width, height,
            endX, endY, width, height, _settings.Display.AnimationDurationMs, () =>
            {
                // 动画完成后隐藏窗口
                if (_settings.Display.UseHide)
                    User32.ShowWindow(hWnd, User32.SW_HIDE);
                else
                    User32.MoveWindow(hWnd, -10000, state.OriginalRect.Top, width, height, true);
            });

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
            _popupCooldowns.Remove(handle);
        }
    }
}