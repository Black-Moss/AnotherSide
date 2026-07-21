# 全局窗口吸附工具 - 待办事项

## ✅ 已完成

### 核心功能
- [x] 窗口枚举和基础信息获取
- [x] 窗口移动检测（鼠标左键 + 位置变化）
- [x] 边缘检测（上下左右 + 四角）
- [x] 吸附操作（方案F：移到屏幕外）
- [x] 弹出操作（鼠标靠近边缘时显示）
- [x] 缩回操作（鼠标离开窗口时隐藏）
- [x] 状态机整合（Normal → Dragging → NearEdge → Snapped → PoppedOut）

### 箭头指示器
- [x] UpdateLayeredWindow 实现像素级透明
- [x] 旋转支持（8个方向）
- [x] 跟随窗口移动
- [x] 紫边修复（Format32bppPArgb）
- [x] 画布大小自适应

### 任务栏兼容
- [x] 弹出窗口考虑任务栏位置（WorkingArea）
- [x] 缩回检测考虑任务栏区域
- [x] 角落任务栏闪烁修复

### 焦点管理
- [x] 弹出时切换焦点到弹出窗口（动画开始时同步切换）
- [x] 缩回时恢复焦点到之前窗口（仅当前台仍是弹出窗口时）
- [x] 桌面场景兼容（排除 WorkerW/Progman/Shell_TrayWnd）
- [x] 显示桌面后弹出不缩回（弹出冷却机制）
- [x] 全屏场景兼容（AttachThreadInput + keybd_event 兜底）

### 动画
- [x] 平滑移动动画（SetWindowPos + SWP_NOREDRAW + Stopwatch）
- [x] 多窗口并发动画（Dictionary<IntPtr, AnimationState>）
- [x] 缩回动画（从弹出位置滑到刚出屏幕，完成后移到远处）

### 设置界面
- [x] TabControl 分页（基本设置/边缘/显示参数/关于）
- [x] 本地化（中/英双语 JSON，snake_case 键）
- [x] 可调参数（吸附距离/检测间隔/弹出阈值/动画时长/缩回冷却）
- [x] 系统托盘集成

### 其他修复
- [x] 关闭程序时自动恢复被吸附的窗口
- [x] 修复非边缘窗口被缩回的 Bug
- [x] 修复闪烁问题（鼠标在窗口范围内才弹出）
- [x] 角落弹出位置修复（直接贴合工作区域角落，不留间隙）
- [x] 最大化窗口跳过吸附
- [x] 拖拽弹出窗口不回弹（SWP_NOMOVE + _isDragging 检查）

---

## 🚀 待实现

### 中优先级
- [ ] 窗口扫描按钮（覆盖层框选窗口，自动获取标题/应用名添加到过滤列表）
- [ ] 当获取到焦点时自动弹出窗口（Alt+Tab 切换到已吸附的窗口时自动弹出）

### 低优先级
- [ ] 边缘指示器增强（3箭头+可调间距+渐变色块样式）

---

## 📁 项目文件结构

```
AnotherSide/
├── Program.cs                          # 程序入口
├── SettingForm.cs                      # 设置界面
├── SettingForm.Designer.cs             # 设置界面设计器
├── arrow.png                           # 箭头图片
├── CHANGELOG.md                        # 更新日志
├── TODO.md                             # 待办事项
│
├── Services/                           # 业务逻辑层
│   ├── WindowSnapService.cs            # 窗口吸附服务（核心）
│   ├── WindowTracker.cs                # 窗口追踪器
│   ├── SettingsService.cs              # 设置管理服务
│   └── LocalizationService.cs          # 本地化服务
│
├── Native/                             # Windows API 封装
│   ├── User32.cs                       # User32 API
│   └── Shell32.cs                      # Shell32 API
│
├── Models/                             # 数据模型
│   └── WindowInfo.cs                   # 窗口信息、状态、设置
│
├── Helpers/                            # 辅助工具
│   ├── ScreenHelper.cs                 # 屏幕辅助（含全屏/桌面检测）
│   ├── AutoStartHelper.cs              # 开机自启动（注册表）
│   ├── FocusHelper.cs                  # 焦点管理
│   ├── WindowAnimator.cs               # 平滑动画（多窗口并发）
│   └── ScreenArrowRenderer.cs          # 箭头渲染器
│
└── Resources/                          # 语言资源
    ├── zh-CN.json                      # 简体中文
    └── en-US.json                      # English
```

---

## 📝 实施日志

| 日期 | 内容 | 状态 |
|------|------|------|
| 2026-07-18 | 项目启动，需求分析 | ✅ |
| 2026-07-18 | 架构设计 | ✅ |
| 2026-07-18 | 核心功能实现 | ✅ |
| 2026-07-19 | 吸附逻辑重写（方案F） | ✅ |
| 2026-07-19 | 箭头指示器（UpdateLayeredWindow） | ✅ |
| 2026-07-19 | 任务栏兼容 | ✅ |
| 2026-07-19 | 角落闪烁修复 | ✅ |
| 2026-07-20 | 本地化 + 设置界面重做（TabControl） | ✅ |
| 2026-07-20 | 平滑移动动画（SetWindowPos + Stopwatch） | ✅ |
| 2026-07-20 | 多窗口并发动画 | ✅ |
| 2026-07-20 | 焦点管理（弹出/缩回/全屏/桌面） | ✅ |
| 2026-07-20 | 显示参数设置页 + 角落/最大化修复 | ✅ |
