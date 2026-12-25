 # 该项目已废弃
 # 改用二代吧 [AnotherSide2](https://github.com/Black-Moss/AnotherSide2)
 
<p align="center">
  <img src="AnotherSide.ico" width="128" height="128" alt="AnotherSide Logo" />
</p>

<h1 align="center">AnotherSide</h1>

<p align="center">
  Windows 桌面窗口吸附工具，类似 QQ/微信的窗口贴边隐藏功能。
</p>

<p align="center">
  <a href="README.md">🇬🇧 English</a>
</p>

---

## 功能特性

| 功能        | 说明                        |
|-----------|---------------------------|
| **边缘吸附**  | 拖拽窗口到屏幕边缘，窗口自动吸附到屏幕外隐藏    |
| **8方向支持** | 支持上下左右4个边缘和4个角落           |
| **平滑动画**  | 流畅的滑入/滑出动画，速度可调           |
| **箭头指示器** | 窗口靠近边缘时显示方向箭头提示           |
| **系统托盘**  | 最小化到托盘静默运行，右键快速操作         |
| **开机自启**  | 可选开机自动启动                  |
| **守护进程**  | 主程序异常退出时自动恢复被隐藏的窗口        |
| **双语界面**  | 支持中文和英文                   |
| **高度可配置** | 吸附距离、动画速度、边缘选择、宽限参数等均可自定义 |

## 快速开始

1. **下载** 最新发布版本（下载链接即将提供）
2. **运行** `AnotherSide.exe`
3. **拖拽** 任意窗口到屏幕边缘或角落，窗口会自动吸附到屏幕外
4. **鼠标靠近** 屏幕边缘，窗口自动弹出
5. **双击** 托盘图标打开设置界面

## 设置说明

AnotherSide 提供了6个设置标签页：

- **基本设置** — 吸附距离、检测间隔、弹出阈值、宽限范围/时间、开机自启、自动监控
- **边缘设置** — 启用/禁用特定边缘和角落
- **显示参数** — 动画时长、缩回冷却、隐藏方式（移到屏幕外或隐藏窗口）
- **过滤设置** — 按窗口标题或应用名设置白名单/黑名单
- **自定义** — 箭头指示器模式、大小、自定义图片
- **关于** — 版本信息

## 从源码构建

### 环境要求

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download) 或更高版本
- Windows 10 或更高版本

### 构建与运行

```bash
git clone https://github.com/Black-Moss/AnotherSide.git
cd AnotherSide
dotnet build
dotnet run
```

## 技术栈

- **语言：** C# (.NET 10.0)
- **UI 框架：** Windows Forms
- **系统 API：** Win32 API (User32, Shell32)

## 开源协议

本项目采用 [GNU 宽松通用公共许可证 v3.0](LICENSE.md)。

## 致谢

- **[Black_Moss](https://github.com/Black-Moss)**
- **[Mimo](https://mimo.mi.com/)**
- **[LongCat](https://longcat.chat/)**
