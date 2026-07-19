using AnotherSide.Models;
using AnotherSide.Native;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace AnotherSide.Helpers;

/// <summary>
/// 箭头指示器 - 使用 UpdateLayeredWindow 实现像素级透明
/// </summary>
public class ScreenArrowRenderer : IDisposable
{
    private ArrowForm? _arrowForm;
    private EdgeType _lastEdge;
    private IntPtr _lastWindow;
    private bool _isShown;
    
    private static Bitmap? _originalArrow;
    
    public static void LoadArrowImage(string path)
    {
        if (File.Exists(path))
        {
            _originalArrow?.Dispose();
            _originalArrow = new Bitmap(path);
        }
    }
    
    public void Show(WindowInfo window, EdgeType edge)
    {
        if (_originalArrow == null)
            return;
        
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
        
        _arrowForm = new ArrowForm(_originalArrow, angle);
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
    
    private (Point pos, int angle) CalculateArrowTransform(Rectangle windowRect, Rectangle screenBounds, EdgeType edge)
    {
        int arrowSize = _originalArrow?.Width ?? 64;
        int halfSize = arrowSize / 2;
        int margin = 10;
        
        // 窗口边缘中心点
        int cx, cy;
        
        switch (edge)
        {
            case EdgeType.Left:
            case EdgeType.TopLeft:
            case EdgeType.BottomLeft:
                cx = windowRect.Left - margin;
                break;
            case EdgeType.Right:
            case EdgeType.TopRight:
            case EdgeType.BottomRight:
                cx = windowRect.Right + margin;
                break;
            case EdgeType.Top:
                cx = windowRect.Left + windowRect.Width / 2;
                break;
            case EdgeType.Bottom:
                cx = windowRect.Left + windowRect.Width / 2;
                break;
            default:
                cx = windowRect.Left + windowRect.Width / 2;
                break;
        }
        
        switch (edge)
        {
            case EdgeType.Top:
            case EdgeType.TopLeft:
            case EdgeType.TopRight:
                cy = windowRect.Top - margin;
                break;
            case EdgeType.Bottom:
            case EdgeType.BottomLeft:
            case EdgeType.BottomRight:
                cy = windowRect.Bottom + margin;
                break;
            case EdgeType.Left:
            case EdgeType.Right:
                cy = windowRect.Top + windowRect.Height / 2;
                break;
            default:
                cy = windowRect.Top + windowRect.Height / 2;
                break;
        }
        
        // 确保箭头完全在屏幕内
        int x = Math.Max(screenBounds.Left + margin, Math.Min(cx - halfSize, screenBounds.Right - arrowSize - margin));
        int y = Math.Max(screenBounds.Top + margin, Math.Min(cy - halfSize, screenBounds.Bottom - arrowSize - margin));
        
        int angle = edge switch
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
    
    public void Dispose()
    {
        Hide();
    }
}

/// <summary>
/// 箭头窗口 - 使用 UpdateLayeredWindow 实现像素级透明
/// </summary>
public class ArrowForm : Form
{
    private Bitmap _rotatedImage;
    
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(
        IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
        IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);
    
    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);
    
    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    
    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
    
    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);
    
    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
    
    private const uint ULW_ALPHA = 0x00000002;
    private const byte AC_SRC_ALPHA = 0x01;
    private const byte AC_SRC_OVER = 0x00;
    
    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }
    
    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx; public int cy; }
    
    [StructLayout(LayoutKind.Sequential)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }
    
    public ArrowForm(Bitmap originalArrow, int angle)
    {
        // 旋转图片（保持32位ARGB格式）
        _rotatedImage = RotateImage(originalArrow, angle);
        
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(_rotatedImage.Width, _rotatedImage.Height);
        
        // 设置分层窗口样式
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
    }
    
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000; // WS_EX_LAYERED
            cp.ExStyle |= 0x20;    // WS_EX_TRANSPARENT
            return cp;
        }
    }
    
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        UpdateLayeredWindowFromBitmap();
    }
    
    private void UpdateLayeredWindowFromBitmap()
    {
        var screenDc = GetDC(IntPtr.Zero);
        var memDc = CreateCompatibleDC(screenDc);
        var hBitmap = _rotatedImage.GetHbitmap(Color.FromArgb(0)); // 32位ARGB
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
        // 计算旋转后需要的画布大小
        double radians = angle * Math.PI / 180.0;
        double cos = Math.Abs(Math.Cos(radians));
        double sin = Math.Abs(Math.Sin(radians));
        int newWidth = (int)(original.Width * cos + original.Height * sin);
        int newHeight = (int)(original.Width * sin + original.Height * cos);
        
        // 使用 Premultiplied Alpha 格式（UpdateLayeredWindow 要求）
        var rotated = new Bitmap(newWidth, newHeight, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(rotated);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Color.Transparent);
        
        // 旋转
        g.TranslateTransform(newWidth / 2f, newHeight / 2f);
        g.RotateTransform(angle);
        g.TranslateTransform(-original.Width / 2f, -original.Height / 2f);
        g.DrawImage(original, 0, 0, original.Width, original.Height);
        
        return rotated;
    }
    
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _rotatedImage?.Dispose();
        }
        base.Dispose(disposing);
    }
}
