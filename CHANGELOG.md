# 更新日志

---

## 2026-07-19 - 边缘指示器功能规划

### 需求

吸附功能"时灵时不灵"，需要一个可视化指示器来：

1. 显示窗口是否进入**待触发状态**（`NearEdge`）
2. 箭头指向最近的屏幕边缘
3. 帮助调试吸附流程

### 设计方案

#### 新增文件：`EdgeIndicatorForm.cs`

一个**透明、置顶、穿透点击**的覆盖窗口，用于绘制边缘指示器。

```
┌─────────────────────────────────────────────┐
│ 屏幕                                        │
│                                             │
│     ┌──────────┐                            │
│     │ 窗口     │                            │
│     │          │ ←→ [→] 指向右边缘          │
│     │          │                            │
│     └──────────┘                            │
│                                             │
│                                     ┌─┐     │
│                                     │█│边缘  │
│                                     └─┘     │
└─────────────────────────────────────────────┘
```

#### 显示规则

| 窗口状态             | 指示器行为           |
|------------------|-----------------|
| `Normal`         | 隐藏              |
| `Dragging`（靠近边缘） | 显示半透明箭头，指向最近边缘  |
| `NearEdge`       | 显示高亮箭头 + 倒计时进度条 |
| `Snapped`        | 隐藏              |

#### 箭头样式

```
左边缘:  ←←← (从窗口左边缘向左)
右边缘:  →→→ (从窗口右边缘向右)
上边缘:  ↑↑↑ (从窗口上边缘向上)
下边缘:  ↓↓↓ (从窗口下边缘向下)
角落:    ↖ ↗ ↙ ↘ (对角线箭头)
```

#### 技术实现

```csharp
// 透明窗口属性
FormBorderStyle = FormBorderStyle.None;
ShowInTaskbar = false;
TopMost = true;
Opacity = 0.7;
BackColor = Color.Magenta; // 透明色
TransparencyKey = Color.Magenta;
```

#### 与 WindowSnapService 集成

```csharp
// WindowSnapService 新增事件
public event Action<WindowInfo, EdgeType, WindowSnapState>? OnEdgeStateChanged;

// CheckNearEdge 中触发
OnEdgeStateChanged?.Invoke(state.Info, nearEdge.Value, state.SnapState);

// EdgeIndicatorForm 订阅
_snapService.OnEdgeStateChanged += (info, edge, snapState) =>
{
    if (snapState == WindowSnapState.NearEdge)
        ShowIndicator(info, edge);
    else
        HideIndicator();
};
```

#### 指示器位置计算

```csharp
// 箭头始终显示在窗口边缘与屏幕边缘之间的中点
void UpdatePosition(WindowInfo window, EdgeType edge)
{
    var screen = ScreenHelper.GetScreenBounds(window.Handle);
    
    switch (edge)
    {
        case EdgeType.Left:
            // 箭头在窗口左边缘左侧
            indicator.X = window.Left - arrowSize;
            indicator.Y = window.Top + window.Height / 2;
            break;
        case EdgeType.Right:
            indicator.X = window.Right;
            indicator.Y = window.Top + window.Height / 2;
            break;
        // ... 其他边缘
    }
}
```

---

## 2026-07-19 - 吸附逻辑 Bug 修复

### 1. 修复"服务启动时误判移动"

**文件**: [`WindowState`](Models/WindowInfo.cs:61)

**问题**: 服务启动时，所有窗口的 `LastPosition` 默认为 `0,0,0,0`，与实际位置差异导致首次检测时误判为"正在移动"。

**修复**: `LastPosition` 初始化为 `info.Rect`（当前窗口位置），`LastMoveTime` 初始化为 `DateTime.UtcNow`。

---

### 2. 修复"原本在边缘的窗口误触发吸附"

**文件**: [`CheckDragging`](Services/WindowSnapService.cs:164)、[`CheckNearEdge`](Services/WindowSnapService.cs:197)

**问题**: 窗口原本就在屏幕边缘附近时，服务启动后会误触发吸附流程。

**修复**: 新增 [`WasNearEdgeWhenMoveStarted`](Models/WindowInfo.cs:74) 字段。只有从**非边缘区域**主动拖到边缘才触发吸附。

---

### 3. 修复"程序自动移动窗口误触发检测"

**文件**: [`IsWindowMoving`](Services/WindowSnapService.cs:398)、[`User32`](Native/User32.cs:149)

**问题**: 最大化、动画、程序自动移动等场景被误判为用户拖动。

**修复**: 添加 `GetAsyncKeyState(VK_LBUTTON)` 检测鼠标左键状态，只有**鼠标左键按下 + 位置变化**才算拖动。

---

### 4. 修复"窗口移出检测范围时状态未重置"

**文件**: [`CheckNearEdge`](Services/WindowSnapService.cs:229)

**问题**: 窗口在 Dragging 状态下移出边缘检测范围后，状态未重置。

**修复**: 窗口仍在移动但已远离所有边缘 → 状态重置为 `Normal`。

---

### 5. 修复"弹出检测阈值硬编码"

**文件**: [`CheckPopup`](Services/WindowSnapService.cs:349)、[`SnapSettings`](Models/WindowInfo.cs:102)

**问题**: 弹出阈值硬编码为 `10px`，用户无法调整。

**修复**: 弹出阈值改为可配置的 `PopupThreshold = 15px`（增加 5px 宽限）。

---

## 2026-07-18 - 项目初始化

- 项目启动，需求分析完成
- 架构设计完成
- Windows API 封装层完成
- 窗口监控服务完成
- 吸附/收缩/弹出逻辑完成
- 设置界面完成
- 系统托盘支持完成
- 项目构建成功
