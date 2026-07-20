# 吸附逻辑问题分析

## 🔍 问题根因

### 问题 1：吸附不触发

**根因**：`UpdateTrackedWindow` 中的 `hasMoved` 检查逻辑有问题

```csharp
if (User32.GetWindowRect(_trackedWindow, out var currentRect))
{
    var hasMoved = currentRect.Left != _trackedWindowStartRect.Left ||
                   currentRect.Top != _trackedWindowStartRect.Top;
    if (hasMoved) _isDragging = true;
}

if (!_isDragging)
    return;  // ← 如果窗口没有移动，直接返回，不检测边缘
```

**问题场景**：
- 用户按住窗口标题栏开始拖拽
- 窗口还没有移动（鼠标还在原位）
- `_isDragging = false` → 直接返回，不检测边缘
- 即使窗口后来移动了，也需要等下一次检测周期

**正确逻辑**：
- 鼠标按下 + 窗口有移动 → 设置 `_isDragging = true`
- 一旦 `_isDragging = true`，后续即使窗口停止移动，也应该继续检测边缘
- 只有鼠标松开时才重置 `_isDragging`

### 问题 2：箭头不显示

**根因**：`HandleEdgeStateChanged` 检查 `_settings.ShowArrow`，但 `_settings` 可能是从旧的设置文件加载的，`ShowArrow` 为 `false`

**解决方案**：
1. 删除旧设置文件（已做）
2. 确保 `SnapSettings.ShowArrow` 默认值为 `true`（已做）
3. 在 `HandleEdgeStateChanged` 中添加日志，确认事件是否触发

---

## 🎯 修复方案

### 方案：修改 `UpdateTrackedWindow` 逻辑

```csharp
private void UpdateTrackedWindow()
{
    if (!_isMouseDown || _trackedWindow == IntPtr.Zero)
        return;

    // 检查窗口是否移动了（用于判断是否在拖拽）
    if (User32.GetWindowRect(_trackedWindow, out var currentRect))
    {
        var hasMoved = currentRect.Left != _trackedWindowStartRect.Left ||
                       currentRect.Top != _trackedWindowStartRect.Top;
        if (hasMoved) _isDragging = true;
    }

    // 即使窗口没有移动，只要鼠标按下且窗口在边缘附近，也应该检测
    // 这样可以处理：用户按住窗口不动，但窗口已经在边缘的情况
    if (!_isDragging)
    {
        // 检查窗口是否已经在边缘附近
        var nearEdge = WindowTracker.GetNearEdge(_trackedWindow, _settings.SnapDistance);
        if (nearEdge.HasValue && _settings.EnabledEdges.Contains(nearEdge.Value))
        {
            // 窗口在边缘附近，但用户没有移动窗口
            // 这种情况不应该触发吸附，但应该显示指示器
            // （指示器显示逻辑在 SettingForm.HandleEdgeStateChanged 中）
        }
        return;
    }

    // 后续逻辑...
}
```

**关键改变**：
- `_isDragging` 只在鼠标按下 + 窗口有移动时设置为 `true`
- 一旦 `_isDragging = true`，后续检测边缘
- 鼠标松开时重置 `_isDragging`

这个逻辑是正确的，问题可能在其他地方。

---

## 🔍 进一步排查

需要检查：
1. `_isMouseDown` 是否正确设置（鼠标按键检测）
2. `_trackedWindow` 是否正确获取（前台窗口检测）
3. `GetNearEdge` 是否正确检测边缘
4. `OnEdgeStateChanged` 事件是否正确触发

建议添加调试日志到关键位置：
```csharp
// 在 UpdateMouseState 中
OnStatusChanged?.Invoke($"鼠标状态: {_isMouseDown}, 跟踪窗口: {_trackedWindow}");

// 在 UpdateTrackedWindow 中
OnStatusChanged?.Invoke($"拖拽状态: {_isDragging}, 窗口移动: {hasMoved}");

// 在 HandleEdgeStateChanged 中
OnStatusChanged?.Invoke($"边缘状态变化: {edge}, {snapState}");
```
