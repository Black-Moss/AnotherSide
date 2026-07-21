using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using AnotherSide.Models;

namespace AnotherSide.Helpers;

// 箭头指示器 - 支持3种模式：无图片 / 单张旋转 / 8方向独立
public class ScreenArrowRenderer : IDisposable
{
    private static Bitmap? _originalArrow;
    private static readonly Dictionary<string, Bitmap> _directionArrows = new();
    private static ArrowSettings? _currentSettings;
    private ArrowForm? _arrowForm;
    private bool _isShown;
    private EdgeType _lastEdge;
    private IntPtr _lastWindow;

    public void Dispose()
    {
        _arrowForm?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     加载箭头设置，根据模式加载图片
    /// </summary>
    public static void LoadSettings(ArrowSettings settings)
    {
        _currentSettings = settings;

        // 清理旧资源
        _originalArrow?.Dispose();
        _originalArrow = null;
        foreach (var bmp in _directionArrows.Values) bmp.Dispose();
        _directionArrows.Clear();

        switch (settings.ImageMode)
        {
            case "single" when !string.IsNullOrEmpty(settings.SingleImagePath):
                var fullPath = ResolveImagePath(settings.SingleImagePath);
                if (File.Exists(fullPath))
                    _originalArrow = LoadAndScale(fullPath, settings.ImageSize);
                break;

            case "per_direction":
                foreach (var (dir, path) in settings.DirectionImages)
                {
                    if (string.IsNullOrEmpty(path)) continue; // 为空时即不需要箭头
                    var dirPath = ResolveImagePath(path);
                    if (File.Exists(dirPath))
                        _directionArrows[dir] = LoadAndScale(dirPath, settings.ImageSize);
                }

                break;
        }
    }

    /// <summary>
    ///     向后兼容：加载单张箭头图片
    /// </summary>
    public static void LoadArrowImage(string path)
    {
        if (!File.Exists(path)) return;
        _originalArrow?.Dispose();
        _originalArrow = LoadAndScale(path, _currentSettings?.ImageSize ?? 64);
    }

    public void Show(WindowInfo window, EdgeType edge)
    {
        // 为空时即不需要箭头
        if (_currentSettings == null || _currentSettings.ImageMode == "none")
            return;

        // 根据模式获取对应图片
        var arrowImage = _currentSettings.ImageMode switch
        {
            "single" => _originalArrow,
            "per_direction" => GetDirectionImage(edge),
            _ => null
        };

        if (arrowImage == null) return;

        var windowRect = new Rectangle(window.Left, window.Top, window.Width, window.Height);
        var screen = Screen.FromRectangle(windowRect);
        var screenBounds = screen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);

        var (pos, angle) = CalculateArrowTransform(windowRect, screenBounds, edge);

        // 如果箭头已存在且角度相同，只更新位置（避免闪烁）
        if (_isShown && _arrowForm != null && _lastEdge == edge && _lastWindow == window.Handle)
        {
            _arrowForm.Location = pos;
            return;
        }

        // 角度或窗口变化，重新创建
        Hide();

        // 单张模式需要旋转，独立方向模式不需要旋转
        _arrowForm = new ArrowForm(arrowImage, _currentSettings.ImageMode == "single" 
            ? angle
            : 0);
        _arrowForm.Location = pos;
        _arrowForm.Show();

        _lastEdge = edge;
        _lastWindow = window.Handle;
        _isShown = true;
    }

    public void Hide()
    {
        if (_arrowForm != null)
        {
            _arrowForm.Close();
            _arrowForm.Dispose();
            _arrowForm = null;
        }

        _isShown = false;
        _lastEdge = EdgeType.None;
        _lastWindow = IntPtr.Zero;
    }

    /// <summary>
    ///     获取指定方向的独立图片
    /// </summary>
    private static Bitmap? GetDirectionImage(EdgeType edge)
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
        // 为空时即不需要箭头：未配置的方向不显示
        return key != "" && _directionArrows.TryGetValue(key, out var bmp)
            ? bmp
            : null;
    }

    /// <summary>
    ///     解析图片路径：绝对路径直接返回，相对路径基于 AppContext.BaseDirectory
    /// </summary>
    private static string ResolveImagePath(string path)
    {
        return Path.IsPathRooted(path)
            ? path
            : Path.Combine(AppContext.BaseDirectory, path);
    }

    /// <summary>
    ///     加载并缩放图片
    /// </summary>
    private static Bitmap LoadAndScale(string path, int targetSize)
    {
        var original = new Bitmap(path);
        if (original.Width == targetSize && original.Height == targetSize)
            return original;

        var scaled = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(scaled);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(original, 0, 0, targetSize, targetSize);
        original.Dispose();
        return scaled;
    }

    private static (Point pos, int angle) CalculateArrowTransform(Rectangle windowRect, Rectangle screenBounds,
        EdgeType edge)
    {
        var arrowSize = _originalArrow?.Width ?? _currentSettings?.ImageSize ?? 64;
        var halfSize = arrowSize / 2;
        const int margin = 10;

        var cx = edge switch
        {
            EdgeType.Left or EdgeType.TopLeft or EdgeType.BottomLeft => windowRect.Left - margin,
            EdgeType.Right or EdgeType.TopRight or EdgeType.BottomRight => windowRect.Right + margin,
            _ => windowRect.Left + windowRect.Width / 2
        };

        var cy = edge switch
        {
            EdgeType.Top or EdgeType.TopLeft or EdgeType.TopRight => windowRect.Top - margin,
            EdgeType.Bottom or EdgeType.BottomLeft or EdgeType.BottomRight => windowRect.Bottom + margin,
            _ => windowRect.Top + windowRect.Height / 2
        };

        var x = Math.Max(screenBounds.Left + margin, Math.Min(cx - halfSize, screenBounds.Right - arrowSize - margin));
        var y = Math.Max(screenBounds.Top + margin, Math.Min(cy - halfSize, screenBounds.Bottom - arrowSize - margin));

        var angle = edge switch
        {
            EdgeType.Right => 0,
            EdgeType.BottomRight => 45,
            EdgeType.Bottom => 90,
            EdgeType.BottomLeft => 135,
            EdgeType.Left => 180,
            EdgeType.TopLeft => 225,
            EdgeType.Top => 270,
            EdgeType.TopRight => 315,
            _ => 0
        };

        return (new Point(x, y), angle);
    }
}

// 箭头窗口 - 使用 UpdateLayeredWindow 实现像素级透明
public partial class ArrowForm : Form
{
    private const uint ULW_ALPHA = 0x00000002;
    private const byte AC_SRC_ALPHA = 0x01;
    private const byte AC_SRC_OVER = 0x00;
    private readonly Bitmap _rotatedImage;

    public ArrowForm(Bitmap originalArrow, int angle)
    {
        // 旋转图片（保持32位ARGB格式）
        _rotatedImage = angle != 0
            ? RotateImage(originalArrow, angle)
            : new Bitmap(originalArrow);

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(_rotatedImage.Width, _rotatedImage.Height);

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000; // WS_EX_LAYERED
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE - 不激活窗口
            cp.ExStyle |= 0x20; // WS_EX_TRANSPARENT
            return cp;
        }
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UpdateLayeredWindow(
        IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
        IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetDC(IntPtr hWnd);

    [LibraryImport("user32.dll")]
    private static partial int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [LibraryImport("gdi32.dll")]
    private static partial IntPtr CreateCompatibleDC(IntPtr hdc);

    [LibraryImport("gdi32.dll")]
    private static partial IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(IntPtr hdc);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(IntPtr hObject);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        UpdateLayeredWindowFromBitmap();
    }

    private void UpdateLayeredWindowFromBitmap()
    {
        var screenDc = GetDC(IntPtr.Zero);
        var memDc = CreateCompatibleDC(screenDc);
        var hBitmap = _rotatedImage.GetHbitmap(Color.FromArgb(0));
        var oldBitmap = SelectObject(memDc, hBitmap);

        var pptDst = new POINT { X = Left, Y = Top };
        var size = new SIZE { cx = _rotatedImage.Width, cy = _rotatedImage.Height };
        var pptSrc = new POINT { X = 0, Y = 0 };
        var blend = new BLENDFUNCTION
        {
            BlendOp = AC_SRC_OVER,
            BlendFlags = 0,
            SourceConstantAlpha = 255,
            AlphaFormat = AC_SRC_ALPHA
        };

        UpdateLayeredWindow(Handle, IntPtr.Zero, ref pptDst, ref size,
            memDc, ref pptSrc, 0, ref blend, ULW_ALPHA);

        SelectObject(memDc, oldBitmap);
        DeleteObject(hBitmap);
        DeleteDC(memDc);
        ReleaseDC(IntPtr.Zero, screenDc);
    }

    private static Bitmap RotateImage(Bitmap original, int angle)
    {
        var radians = angle * Math.PI / 180.0;
        var cos = Math.Abs(Math.Cos(radians));
        var sin = Math.Abs(Math.Sin(radians));
        var newWidth = (int)(original.Width * cos + original.Height * sin);
        var newHeight = (int)(original.Width * sin + original.Height * cos);

        var rotated = new Bitmap(newWidth, newHeight, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(rotated);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Color.Transparent);

        g.TranslateTransform(newWidth / 2f, newHeight / 2f);
        g.RotateTransform(angle);
        g.TranslateTransform(-original.Width / 2f, -original.Height / 2f);
        g.DrawImage(original, 0, 0, original.Width, original.Height);

        return rotated;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _rotatedImage.Dispose();
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE
    {
        public int cx;
        public int cy;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }
}