using AnotherSide.Native;

namespace AnotherSide.Helpers;

/// <summary>
/// 窗口平滑移动动画器
/// 使用定时器实现平滑的窗口位置过渡
/// </summary>
public class WindowAnimator : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private IntPtr _targetHwnd;
    private int _startX, _startY, _startWidth, _startHeight;
    private int _endX, _endY, _endWidth, _endHeight;
    private DateTime _startTime;
    private int _durationMs;
    private Action? _onComplete;
    private bool _isAnimating;

    public WindowAnimator()
    {
        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = 16; // ~60fps
        _timer.Tick += OnTick;
    }

    /// <summary>
    /// 是否正在播放动画
    /// </summary>
    public bool IsAnimating => _isAnimating;

    /// <summary>
    /// 开始动画（自动获取起始位置）
    /// </summary>
    public void Animate(IntPtr hWnd, int targetX, int targetY, int targetWidth, int targetHeight,
        int durationMs = 200, Action? onComplete = null)
    {
        // 获取当前位置
        if (User32.GetWindowRect(hWnd, out var rect))
        {
            Animate(hWnd, rect.Left, rect.Top, rect.Width, rect.Height,
                targetX, targetY, targetWidth, targetHeight, durationMs, onComplete);
        }
        else
        {
            // 无法获取位置，直接跳到目标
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

        _startTime = DateTime.UtcNow;
        _isAnimating = true;
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!_isAnimating) return;

        var elapsed = DateTime.UtcNow - _startTime;
        var progress = Math.Min(elapsed.TotalMilliseconds / _durationMs, 1.0);

        // 使用缓动函数（ease-out）
        var easedProgress = 1 - Math.Pow(1 - progress, 3);

        var currentX = (int)(_startX + (_endX - _startX) * easedProgress);
        var currentY = (int)(_startY + (_endY - _startY) * easedProgress);
        var currentWidth = (int)(_startWidth + (_endWidth - _startWidth) * easedProgress);
        var currentHeight = (int)(_startHeight + (_endHeight - _startHeight) * easedProgress);

        User32.MoveWindow(_targetHwnd, currentX, currentY, currentWidth, currentHeight, true);

        if (progress >= 1.0)
        {
            CompleteAnimation();
        }
    }

    private void CompleteAnimation()
    {
        _timer.Stop();
        _isAnimating = false;
        _onComplete?.Invoke();
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
    }
}
