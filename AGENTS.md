# AGENTS.md

This file provides guidance to agents when working with code in this repository.

## 项目概述

这是一个 Windows 桌面窗口吸附工具，类似 QQ/微信的窗口贴边隐藏功能。

## 技术栈

- **语言**: C# (.NET 10.0)
- **框架**: Windows Forms
- **构建**: `dotnet build`
- **运行**: `dotnet run`

## 项目结构

```
AnotherSide/
├── Program.cs              # 程序入口
├── SettingForm.cs          # 设置界面（TabControl）
├── Services/
│   ├── WindowSnapService.cs   # 核心吸附逻辑（状态机）
│   ├── WindowTracker.cs       # 窗口追踪器
│   ├── SettingsService.cs     # 设置持久化
│   └── LocalizationService.cs # 本地化（JSON）
├── Native/
│   ├── User32.cs           # Win32 API 封装
│   └── Shell32.cs          # Shell API 封装
├── Models/
│   └── WindowInfo.cs       # 数据模型（WindowState, EdgeType, SnapSettings）
├── Helpers/
│   ├── ScreenHelper.cs     # 屏幕/任务栏检测
│   └── ScreenArrowRenderer.cs # 箭头指示器渲染
└── Resources/
    ├── zh-CN.json          # 中文语言包
    └── en-US.json          # 英文语言包
```

## 关键设计决策

1. **吸附方案**: 使用 `MoveWindow(-10000, ...)` 移到屏幕外（方案F），不用 `HWND_BOTTOM`，避免被"显示桌面"影响
2. **弹出检测**: 鼠标靠近屏幕边缘 + 在窗口范围内才弹出
3. **缩回检测**: 鼠标离开窗口区域 → 缩回
4. **任务栏兼容**: 使用 `WorkingArea`（排除任务栏）而非 `ScreenBounds`
5. **箭头指示器**: 使用 `UpdateLayeredWindow` 实现像素级透明

## 常见问题

- **闪烁**: 需要检查 `cursorInWindowRange` 和 `cursorInTaskbarArea` 的逻辑
- **不弹出**: 检查 `EnabledEdges` 设置和 `PopupThreshold` 值
- **缩回太快**: 检查 `SnapBackCooldownMs` 冷却时间
