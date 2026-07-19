using AnotherSide.Models;
using AnotherSide.Helpers;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace AnotherSide;

// 边缘指示器 - 小窗口定位在窗口边缘，不覆盖整个屏幕
public class EdgeIndicatorForm : Form
{
    private EdgeType _currentEdge = EdgeType.None;
    private Rectangle _windowRect;
    private Size _screenSize;
    
    public EdgeIndicatorForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        Size = new Size(120, 120);
        Visible = false;
        
        var _ = Handle;
    }
    
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x20; // WS_EX_TRANSPARENT - 鼠标穿透
            return cp;
        }
    }
    
    // 显示指示器
    public void ShowIndicator(WindowInfo window, EdgeType edge)
    {
        _currentEdge = edge;
        _windowRect = new Rectangle(window.Left, window.Top, window.Width, window.Height);
        _screenSize = ScreenHelper.GetScreenBounds(window.Handle).Size;
        
        // 根据边缘方向定位
        Location = CalculatePosition(edge);
        
        if (!Visible) Show();
        Invalidate();
        BringToFront();
    }
    
    // 隐藏指示器
    public new void Hide()
    {
        _currentEdge = EdgeType.None;
        base.Visible = false;
    }
    
    // 计算指示器位置（放在窗口靠近屏幕边缘的一侧）
    private Point CalculatePosition(EdgeType edge)
    {
        int cx = 0, cy = 0;
        int margin = 5;
        
        switch (edge)
        {
            case EdgeType.Left:
                cx = _windowRect.Left - 120 - margin;
                cy = _windowRect.Top + _windowRect.Height / 2 - 60;
                break;
            case EdgeType.Right:
                cx = _windowRect.Right + margin;
                cy = _windowRect.Top + _windowRect.Height / 2 - 60;
                break;
            case EdgeType.Top:
                cx = _windowRect.Left + _windowRect.Width / 2 - 60;
                cy = _windowRect.Top - 120 - margin;
                break;
            case EdgeType.Bottom:
                cx = _windowRect.Left + _windowRect.Width / 2 - 60;
                cy = _windowRect.Bottom + margin;
                break;
            case EdgeType.TopLeft:
                cx = _windowRect.Left - 120 - margin;
                cy = _windowRect.Top - 120 - margin;
                break;
            case EdgeType.TopRight:
                cx = _windowRect.Right + margin;
                cy = _windowRect.Top - 120 - margin;
                break;
            case EdgeType.BottomLeft:
                cx = _windowRect.Left - 120 - margin;
                cy = _windowRect.Bottom + margin;
                break;
            case EdgeType.BottomRight:
                cx = _windowRect.Right + margin;
                cy = _windowRect.Bottom + margin;
                break;
        }
        
        // 确保不超出屏幕（包括任务栏）
        cx = Math.Max(0, Math.Min(cx, _screenSize.Width - 120));
        cy = Math.Max(0, Math.Min(cy, _screenSize.Height - 120));
        
        return new Point(cx, cy);
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        
        var g = e.Graphics;
        g.Clear(Color.Magenta); // 透明背景
        
        if (_currentEdge == EdgeType.None) return;
        
        g.SmoothingMode = SmoothingMode.AntiAlias;
        
        float dirX = GetDirectionX(_currentEdge);
        float dirY = GetDirectionY(_currentEdge);
        var positions = GetArrowPositions();
        
        foreach (var pos in positions)
            DrawArrow(g, pos.X, pos.Y, dirX, dirY);
    }
    
    // 三个箭头位置：窗口边缘的上中下（或左中右）
    private PointF[] GetArrowPositions()
    {
        float center = 60f;
        float spread = 30f;
        
        return _currentEdge switch
        {
            EdgeType.Left or EdgeType.Right => // 垂直排列
            [
                new PointF(center, center - spread),
                new PointF(center, center),
                new PointF(center, center + spread)
            ],
            EdgeType.Top or EdgeType.Bottom => // 水平排列
            [
                new PointF(center - spread, center),
                new PointF(center, center),
                new PointF(center + spread, center)
            ],
            _ => // 角落：单个箭头
            [
                new PointF(center, center)
            ]
        };
    }
    
    private void DrawArrow(Graphics g, float cx, float cy, float dirX, float dirY)
    {
        float arrowLength = 20f;
        float headSize = 10f;
        
        using var brush = new SolidBrush(Color.FromArgb(220, 255, 60, 60));
        using var pen = new Pen(Color.FromArgb(220, 255, 60, 60), 2.5f);
        
        float tailX = cx - dirX * arrowLength * 0.4f;
        float tailY = cy - dirY * arrowLength * 0.4f;
        float tipX = cx + dirX * arrowLength * 0.4f;
        float tipY = cy + dirY * arrowLength * 0.4f;
        
        g.DrawLine(pen, tailX, tailY, tipX, tipY);
        
        float angle = MathF.Atan2(dirY, dirX);
        float perpX = -MathF.Sin(angle) * headSize * 0.5f;
        float perpY = MathF.Cos(angle) * headSize * 0.5f;
        float baseX = tipX - dirX * headSize * 0.6f;
        float baseY = tipY - dirY * headSize * 0.6f;
        
        g.FillPolygon(brush, new[]
        {
            new PointF(tipX, tipY),
            new PointF(baseX + perpX, baseY + perpY),
            new PointF(baseX - perpX, baseY - perpY)
        });
    }
    
    private float GetDirectionX(EdgeType edge) => edge switch
    {
        EdgeType.Left => -1f, EdgeType.Right => 1f,
        EdgeType.TopLeft => -0.7f, EdgeType.TopRight => 0.7f,
        EdgeType.BottomLeft => -0.7f, EdgeType.BottomRight => 0.7f,
        _ => 0f
    };
    
    private float GetDirectionY(EdgeType edge) => edge switch
    {
        EdgeType.Top => -1f, EdgeType.Bottom => 1f,
        EdgeType.TopLeft => -0.7f, EdgeType.TopRight => -0.7f,
        EdgeType.BottomLeft => 0.7f, EdgeType.BottomRight => 0.7f,
        _ => 0f
    };
}
