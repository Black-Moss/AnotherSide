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

### 其他
- [x] 关闭程序时自动恢复被吸附的窗口
- [x] 修复非边缘窗口被缩回的 Bug
- [x] 修复闪烁问题（鼠标在窗口范围内才弹出）

---

## 🚀 待实现

### 高优先级
- [ ] 设置界面本地化（中/英双语 JSON）
- [ ] 焦点切换优化
- [ ] 平滑移动动画（平移）

### 中优先级
- [ ] 平滑移动动画（缓动）
- [ ] 多箭头显示（3个箭头）
- [ ] 每个方向独立箭头图片

### 低优先级
- [ ] 方案 E：SW_HIDE 完全隐藏窗口
- [ ] 吸附到任务栏侧时最小化
- [ ] 白名单/黑名单
- [ ] 开机自启动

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
│   ├── ScreenHelper.cs                 # 屏幕辅助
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
