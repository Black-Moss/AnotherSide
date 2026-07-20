using System.Diagnostics;
using AnotherSide.Native;

namespace AnotherSide.Helpers;

// 窗口平滑移动动画器
// 使用 SetWindowPos + SWP_NOREDRAW 减少每帧重绘开销
// 使用 Stopwatch 进行高精度计时
public class WindowAnimator : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private IntPtr _targetHwnd;
    private int _startX, _startY, _startWidth, _startHeight;
    private int _endX, _endY, _endWidth, _endHeight;
    private readonly Stopwatch _stopwatch = new();
    private int _durationMs;
    private Action? _onComplete;
    private bool _isAnimating;

    // SetWindowPos 标志：不改变大小、不激活、不改变Z序、不重绘
    private const uint SWP_FLAGS_NOREDRAW = User32.SWP_NOSIZE | User32.SWP_NOACTIVATE | User32.SWP_NOZORDER;

    // 最后一帧：去掉 SWP_NOREDRAW，触发窗口重绘
    private const uint SWP_FLAGS_FINAL = User32.SWP_NOACTIVATE | User32.SWP_NOZORDER;

    public WindowAnimator()
    {
        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = 16; // ~60fps
        _timer.Tick += OnTick;
    }

    // 是否正在播放动画
    public bool IsAnimating => _isAnimating;

    // 开始动画（自动获取起始位置）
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

    // 开始动画（指定起始位置）
    public void Animate(IntPtr hWnd,
        int startX, int startY, int startWidth, int startHeight,
        int targetX, int targetY, int targetWidth, int targetHeight,
        int durationMs = 200, Action? onComplete = null)
    {
        if (_isAnimating)
        {
            _timer.Stop();
        }

        _targetHwnd = hWnd;
        _startX = startX;
        _startY = startY;
        _startWidth = startWidth;
        _startHeight = startHeight;
        _endX = targetX;
        _endY = targetY;
        _endWidth = targetWidth;
        _endHeight = targetHeight;
        _durationMs = durationMs;
        _onComplete = onComplete;

        // 使用 Stopwatch 精确计时
        _stopwatch.Restart();
        _isAnimating = true;
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!_isAnimating) return;

        var elapsedMs = _stopwatch.Elapsed.TotalMilliseconds;
        var progress = Math.Min(elapsedMs / _durationMs, 1.0);

        // 使用缓动函数（ease-out cubic）
        var easedProgress = 1 - Math.Pow(1 - progress, 3);

        var currentX = (int)(_startX + (_endX - _startX) * easedProgress);
        var currentY = (int)(_startY + (_endY - _startY) * easedProgress);
        var currentWidth = (int)(_startWidth + (_endWidth - _startWidth) * easedProgress);
        var currentHeight = (int)(_startHeight + (_endHeight - _startHeight) * easedProgress);

        if (progress >= 1.0)
        {
            // 最后一帧：使用带重绘的标志，确保窗口最终状态正确显示
            User32.SetWindowPos(_targetHwnd, IntPtr.Zero, _endX, _endY, _endWidth, _endHeight, SWP_FLAGS_FINAL);
            CompleteAnimation();
        }
        else
        {
            // 中间帧：跳过重绘，减少开销
            User32.SetWindowPos(_targetHwnd, IntPtr.Zero, currentX, currentY, currentWidth, currentHeight,
                SWP_FLAGS_NOREDRAW);
        }
    }

    private void CompleteAnimation()
    {
        _timer.Stop();
        _stopwatch.Stop();
        _isAnimating = false;
        _onComplete?.Invoke();
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        _stopwatch.Stop();
        GC.SuppressFinalize(this);
    }
}