using System.Diagnostics;
using AnotherSide.Native;

namespace AnotherSide.Helpers;

/// <summary>
/// 窗口平滑移动动画器（支持多窗口并发动画）
/// 每个窗口句柄对应独立的动画状态，可同时处理多个窗口
/// </summary>
public class WindowAnimator : IDisposable
{
    private class AnimationState
    {
        public IntPtr Handle;
        public int StartX, StartY, StartWidth, StartHeight;
        public int EndX, EndY, EndWidth, EndHeight;
        public int DurationMs;
        public Action? OnComplete;
    }

    private readonly System.Windows.Forms.Timer _timer;
    private readonly Dictionary<IntPtr, AnimationState> _animations = new();
    private readonly Stopwatch _stopwatch = new();
    private DateTime _lastTickTime;

    public WindowAnimator()
    {
        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = 16; // ~60fps
        _timer.Tick += OnTick;
    }

    /// <summary>
    /// 是否有动画正在播放
    /// </summary>
    public bool IsAnimating => _animations.Count > 0;

    /// <summary>
    /// 开始动画（自动获取起始位置）
    /// </summary>
    public void Animate(IntPtr hWnd, int targetX, int targetY, int targetWidth, int targetHeight,
        int durationMs = 200, Action? onComplete = null)
    {
        if (User32.GetWindowRect(hWnd, out var rect))
        {
            Animate(hWnd, rect.Left, rect.Top, rect.Width, rect.Height,
                targetX, targetY, targetWidth, targetHeight, durationMs, onComplete);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// 开始动画（指定起始位置）
    /// </summary>
    public void Animate(IntPtr hWnd,
        int startX, int startY, int startWidth, int startHeight,
        int targetX, int targetY, int targetWidth, int targetHeight,
        int durationMs = 200, Action? onComplete = null)
    {
        // 如果该窗口已有动画，直接覆盖
        _animations[hWnd] = new AnimationState
        {
            Handle = hWnd,
            StartX = startX, StartY = startY,
            StartWidth = startWidth, StartHeight = startHeight,
            EndX = targetX, EndY = targetY,
            EndWidth = targetWidth, EndHeight = targetHeight,
            DurationMs = durationMs,
            OnComplete = onComplete
        };

        if (!_timer.Enabled)
        {
            _lastTickTime = DateTime.UtcNow;
            _stopwatch.Restart();
            _timer.Start();
        }
    }

    /// <summary>
    /// 停止指定窗口的动画
    /// </summary>
    public void StopAnimation(IntPtr hWnd)
    {
        _animations.Remove(hWnd);
        if (_animations.Count == 0)
        {
            _timer.Stop();
            _stopwatch.Stop();
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_animations.Count == 0) return;

        var now = DateTime.UtcNow;
        var elapsedMs = _stopwatch.Elapsed.TotalMilliseconds;

        var toRemove = new List<IntPtr>();

        foreach (var (hWnd, state) in _animations)
        {
            var progress = Math.Min(elapsedMs / state.DurationMs, 1.0);

            // 使用缓动函数（ease-out cubic）
            var easedProgress = 1 - Math.Pow(1 - progress, 3);

            var currentX = (int)(state.StartX + (state.EndX - state.StartX) * easedProgress);
            var currentY = (int)(state.StartY + (state.EndY - state.StartY) * easedProgress);
            var currentWidth = (int)(state.StartWidth + (state.EndWidth - state.StartWidth) * easedProgress);
            var currentHeight = (int)(state.StartHeight + (state.EndHeight - state.StartHeight) * easedProgress);

            if (progress >= 1.0)
            {
                // 最后一帧：使用带重绘的标志
                User32.SetWindowPos(hWnd, IntPtr.Zero, state.EndX, state.EndY, state.EndWidth, state.EndHeight,
                    User32.SWP_NOACTIVATE | User32.SWP_NOZORDER);
                toRemove.Add(hWnd);
                state.OnComplete?.Invoke();
            }
            else
            {
                // 中间帧：跳过重绘
                User32.SetWindowPos(hWnd, IntPtr.Zero, currentX, currentY, currentWidth, currentHeight,
                    User32.SWP_NOSIZE | User32.SWP_NOACTIVATE | User32.SWP_NOZORDER | 0x0200 /* SWP_NOREDRAW */);
            }
        }

        foreach (var hWnd in toRemove)
            _animations.Remove(hWnd);

        if (_animations.Count == 0)
        {
            _timer.Stop();
            _stopwatch.Stop();
        }

        _lastTickTime = now;
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _animations.Clear();
        _stopwatch.Stop();
        GC.SuppressFinalize(this);
    }
}
