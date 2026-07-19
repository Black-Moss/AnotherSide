using AnotherSide.Models;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace AnotherSide;

// 边缘指示器 - 显示3个箭头指向吸附方向，始终在最顶层
public class EdgeIndicatorForm : Form
{
    private EdgeType _currentEdge = EdgeType.None;
    private Rectangle _windowRect;
    
    public EdgeIndicatorForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        Size = new Size(200, 200);
        Visible = false;
        
        // 确保句柄创建
        var _ = Handle;
    }
    
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x20; // WS_EX_TRANSPARENT - 鼠标穿透
            cp.ExStyle |= 0x80000; // WS_EX_LAYERED
            return cp;
        }
    }
    
    // 显示指示器 - 定位在窗口的吸附方向边缘
    public void ShowIndicator(WindowInfo window, EdgeType edge)
    {
        _currentEdge = edge;
        _windowRect = new Rectangle(window.Left, window.Top, window.Width, window.Height);
        
        // 定位在窗口靠近屏幕边缘的一侧
        Location = CalculatePosition(edge);
        Size = new Size(200, 200);
        
        if (!Visible)
            Show();
        
        Invalidate();
        BringToFront();
    }
    
    // 隐藏指示器
    public new void Hide()
    {
        _currentEdge = EdgeType.None;
        base.Visible = false;
    }
    
    // 计算指示器位置
    private Point CalculatePosition(EdgeType edge)
    {
        int margin = 10;
        
        return edge switch
        {
            // 左侧：箭头在窗口左边缘外侧
            EdgeType.Left => new Point(
                _windowRect.Left - 200 - margin,
                _windowRect.Top + _windowRect.Height / 2 - 100),
            // 右侧：箭头在窗口右边缘外侧
            EdgeType.Right => new Point(
                _windowRect.Right + margin,
                _windowRect.Top + _windowRect.Height / 2 - 100),
            // 上侧：箭头在窗口上边缘外侧
            EdgeType.Top => new Point(
                _windowRect.Left + _windowRect.Width / 2 - 100,
                _windowRect.Top - 200 - margin),
            // 下侧：箭头在窗口下边缘外侧
            EdgeType.Bottom => new Point(
                _windowRect.Left + _windowRect.Width / 2 - 100,
                _windowRect.Bottom + margin),
            // 角落
            EdgeType.TopLeft => new Point(
                _windowRect.Left - 200 - margin,
                _windowRect.Top - 200 - margin),
            EdgeType.TopRight => new Point(
                _windowRect.Right + margin,
                _windowRect.Top - 200 - margin),
            EdgeType.BottomLeft => new Point(
                _windowRect.Left - 200 - margin,
                _windowRect.Bottom + margin),
            EdgeType.BottomRight => new Point(
                _windowRect.Right + margin,
                _windowRect.Bottom + margin),
            _ => new Point(0, 0)
        };
    }
    
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        
        var g = e.Graphics;
        g.Clear(Color.Magenta); // 透明背景
        
        if (_currentEdge == EdgeType.None) return;
        
        g.SmoothingMode = SmoothingMode.AntiAlias;
        
        // 绘制3个箭头
        float dirX = GetDirectionX(_currentEdge);
        float dirY = GetDirectionY(_currentEdge);
        
        var positions = GetArrowPositions();
        foreach (var pos in positions)
            DrawArrow(g, pos.X, pos.Y, dirX, dirY);
    }
    
    // 3个箭头的位置（垂直或水平排列）
    private PointF[] GetArrowPositions()
    {
        float center = 100f; // 200x200 的中心
        float spread = 40f;
        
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
    
    // 绘制箭头（线段 + 三角形头部）
    private void DrawArrow(Graphics g, float cx, float cy, float dirX, float dirY)
    {
        float arrowLength = 60f;
        float headSize = 20f;
        
        using var brush = new SolidBrush(Color.FromArgb(220, 255, 50, 50));
        using var pen = new Pen(Color.FromArgb(220, 255, 50, 50), 3f);
        
        // 箭头线段
        float tailX = cx - dirX * arrowLength * 0.3f;
        float tailY = cy - dirY * arrowLength * 0.3f;
        float tipX = cx + dirX * arrowLength * 0.5f;
        float tipY = cy + dirY * arrowLength * 0.5f;
        
        g.DrawLine(pen, tailX, tailY, tipX, tipY);
        
        // 箭头头部三角形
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
