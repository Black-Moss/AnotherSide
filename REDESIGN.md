# 箭头指示器方案详细分析

## 方案 A：GDI+ 直接绘制到屏幕

### 原理

使用 `Graphics.FromHdc(GetDC(IntPtr.Zero))` 获取屏幕设备上下文，直接在屏幕上绘制箭头。

### 代码示例

```csharp
public class ScreenArrowRenderer
{
    private Rectangle _lastRect; // 上一次绘制的区域（用于清除）
    
    public void DrawArrows(IntPtr hWnd, EdgeType edge)
    {
        var g = Graphics.FromHdc(User32.GetDC(IntPtr.Zero));
        
        // 清除上一次绘制
        if (_lastRect != Rectangle.Empty)
            g.FillRectangle(Brushes.Black, _lastRect); // 或用背景色覆盖
        
        // 绘制箭头
        var pos = CalculatePosition(hWnd, edge);
        DrawArrow(g, pos, edge);
        
        _lastRect = pos;
        User32.ReleaseDC(IntPtr.Zero, g.GetHdc());
        g.Dispose();
    }
    
    public void Clear()
    {
        var g = Graphics.FromHdc(User32.GetDC(IntPtr.Zero));
        if (_lastRect != Rectangle.Empty)
            g.FillRectangle(Brushes.Black, _lastRect);
        User32.ReleaseDC(IntPtr.Zero, g.GetHdc());
        g.Dispose();
    }
}
```

### 优点

- 最简单，不涉及窗口管理
- 不受窗口层级影响（直接绘制到屏幕 DC）
- 无窗口创建开销

### 缺点

- 需要手动清除（每帧重绘可能闪烁）
- `GetDC(IntPtr.Zero)` 获取的是整个屏幕的 DC，绘制内容不会被其他窗口遮挡
- 需要处理多显示器
- 清除时可能覆盖其他内容

---

## 方案 B：分层窗口 + UpdateLayeredWindow

### 原理

使用 `WS_EX_LAYERED` 扩展样式创建分层窗口，通过 `UpdateLayeredWindow` API 更新位图，实现像素级透明。

### 代码示例

```csharp
public class LayeredArrowForm : Form
{
    private Bitmap _bitmap;
    private IntPtr _hBitmap;
    
    public LayeredArrowForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(200, 200);
        
        // 不设置 TransparencyKey，用 UpdateLayeredWindow 控制透明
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
    
    public void ShowArrows(IntPtr targetHwnd, EdgeType edge)
    {
        var windowRect = GetWindowRect(targetHwnd);
        Location = CalculatePosition(windowRect, edge);
        Size = new Size(200, 200);
        
        // 创建位图并绘制箭头
        _bitmap = new Bitmap(200, 200);
        using var g = Graphics.FromImage(_bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        DrawArrows(g, edge);
        
        // 使用 UpdateLayeredWindow 更新
        UpdateLayeredWindow();
        
        if (!Visible) Show();
    }
    
    private void UpdateLayeredWindow()
    {
        var hdc = User32.GetDC(IntPtr.Zero);
        var memDc = Gdi32.CreateCompatibleDC(hdc);
        var oldBitmap = Gdi32.SelectObject(memDc, _hBitmap);
        
        var pptDst = new POINT { X = Left, Y = Top };
        var size = new SIZE { cx = Width, cy = Height };
        var pptSrc = new POINT { X = 0, Y = 0 };
        var blend = new BLENDFUNCTION
        {
            BlendOp = 0, // AC_SRC_OVER
            BlendFlags = 0,
            SourceConstantAlpha = 255,
            AlphaFormat = 1 // AC_SRC_ALPHA
        };
        
        User32.UpdateLayeredWindow(Handle, hdc, ref pptDst, ref size, 
            memDc, ref pptSrc, 0, ref blend, 2);
        
        Gdi32.SelectObject(memDc, oldBitmap);
        Gdi32.DeleteDC(memDc);
        User32.ReleaseDC(IntPtr.Zero, hdc);
    }
}
```

### 优点

- 真正的像素级透明（通过 Alpha 通道）
- 无闪烁（双缓冲更新）
- 窗口系统管理绘制，性能好
- 不会覆盖其他内容

### 缺点

- 需要额外的 P/Invoke：`UpdateLayeredWindow`、`CreateCompatibleDC`、`SelectObject` 等
- 需要手动管理位图资源（`Bitmap` → `HBITMAP`）
- 代码复杂度较高
- 需要处理 DPI 缩放

---

## 📊 对比总结

| 特性   | 方案 A（GDI+）       | 方案 B（分层窗口）                    |
|------|------------------|-------------------------------|
| 透明度  | 手动清除（可能闪烁）       | 像素级 Alpha 透明                  |
| 层级   | 直接绘制到屏幕，不受窗口层级影响 | 需要 `TopMost`                  |
| 性能   | 每帧重绘，中等          | 只在需要时更新，好                     |
| 代码量  | 少（~50行）          | 多（~150行）                      |
| 依赖   | 只需 `user32.dll`  | 需要 `user32.dll` + `gdi32.dll` |
| 清除   | 手动覆盖清除           | 窗口隐藏即清除                       |
| 多显示器 | 需要处理             | 自动处理                          |
| DPI  | 需要处理             | 需要处理                          |

---

## 🎯 推荐

**方案 B（分层窗口）** 更适合长期维护：

- 像素级透明，视觉效果最好
- 无闪烁
- 窗口系统管理，代码更清晰

**方案 A（GDI+）** 适合快速验证：

- 代码简单，容易理解
- 但清除逻辑容易出 bug
