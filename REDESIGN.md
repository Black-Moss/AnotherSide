# 本地化系统 + 设置界面规划

## 🔍 当前状态分析

### 已有功能
- `LocalizationService` - JSON 加载、`GetString()`、`SetLanguage()`、`OnLanguageChanged` 事件
- `Resources/zh-CN.json` 和 `Resources/en-US.json` - 基础翻译（43个键）
- `SettingForm` - 语言下拉框、`UpdateUILanguage()` 方法
- `LanguageInfo` 模型 - 语言信息

### 问题
1. `PropertyGrid` 不支持本地化（属性名和描述显示为英文）
2. `SnapSettings` 的属性没有 `[DisplayName]`/`[Description]` 特性
3. 新功能（箭头、角落、退出恢复等）缺少翻译键
4. `UpdateUILanguage` 逻辑复杂，多个循环遍历按钮

---

## 🎯 本地化系统改进

### 1. SnapSettings 添加本地化特性

```csharp
[DisplayName("SnapDistance")]  // 使用本地化键
[Description("SnapDistanceDesc")]
public int SnapDistance { get; set; } = 20;
```

但 `PropertyGrid` 的 `[DisplayName]` 不支持动态切换。需要用自定义 `TypeConverter` 或改用普通控件。

### 2. 改用普通控件替代 PropertyGrid

**方案 A**：保持 PropertyGrid，用自定义 `TypeDescriptor` 实现本地化
- 复杂度高，不推荐

**方案 B**：用普通控件（Label + NumericUpDown + CheckBox）
- 简单直接，完全可控
- 每个控件用 `loc.GetString("key")` 设置文本
- 语言切换时更新所有控件文本

**推荐方案 B**

### 3. JSON 语言文件扩展

需要新增的键：
- Arrow 相关：`ShowArrow`、`ArrowSize`
- 角落相关：`EnableCorners`
- 退出恢复：`RestoreOnExit`
- 弹出阈值：`PopupThreshold`
- 单位：`Pixels`、`Milliseconds`（已有）

---

## 📋 设置界面重构计划

### 布局设计

```
┌─────────────────────────────────────────┐
│ 全局窗口吸附工具 - 设置                  │
├─────────────────────────────────────────┤
│ 基本设置                                │
│   吸附距离: [20    ] px                  │
│   检测间隔: [50    ] ms                  │
│   弹出阈值: [15    ] px                  │
│                                         │
│ 功能开关                                │
│   ☑ 开机自启动                          │
│   ☑ 显示箭头指示器                      │
│   ☑ 退出时恢复窗口                      │
│                                         │
│ 启用边缘                                │
│   ☑ 左  ☑ 右  ☑ 上  ☑ 下              │
│   ☐ 左上 ☐ 右上 ☐ 左下 ☐ 右下          │
│                                         │
│ 语言: [简体中文 ▼]                       │
├─────────────────────────────────────────┤
│ [启动监控] [停止监控] [记录布局] [恢复布局] │
│ [取消] [确定] [应用]                     │
├─────────────────────────────────────────┤
│ 状态栏                                   │
└─────────────────────────────────────────┘
```

### 实施步骤

1. **扩展 JSON 语言文件** - 添加新功能的翻译键
2. **创建设置面板控件** - 替换 PropertyGrid 为普通控件
3. **实现本地化绑定** - 语言切换时更新所有控件
4. **保存/加载设置** - 使用 SettingsService
