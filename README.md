<div align="center">

# PCL 下载解锁

[最新版本下载](https://github.com/BiliKyaru/PCLDownloadUnlock/releases/latest) |
[提交问题](https://github.com/BiliKyaru/PCLDownloadUnlock/issues) |
[PCL CE 仓库](https://github.com/PCL-Community/PCL-CE)

</div>

PCL 下载解锁是一个独立的小工具，用于解除 **PCL Community Edition（PCL CE）** 在中国大陆地区的下载与安装限制！

本工具仅对单文件包中的 `PCL.RestrictedFeaturePolicy` 两个方法做**等长二进制 IL 补丁**，不修改元数据、不改变文件大小，也不注入额外代码。

## 💻 支持平台

| 版本 | 架构 | 支持情况 | 环境要求 |
|---|---|---|---|
| Windows 11 22H2 或以上 | x64 | ✅ 完整支持 | 无需安装 .NET（自包含单文件） |
| Windows 10 21H2 / 22H2 | x64 | ✅ 完整支持 | 无需安装 .NET（自包含单文件） |
| 其他 Windows 版本 | x86 / ARM64 | ❌ 不支持 | / |

**注**：从源码构建需要安装 [.NET 10 SDK](https://get.dot.net/10)。

## ⚙️ 补丁原理

PCL CE 的 [PR #3673](https://github.com/PCL-Community/PCL-CE/pull/3673) 引入了区域限制逻辑。所有拦截点都集中在单文件包内 `Plain Craft Launcher 2.dll` 的 `PCL.RestrictedFeaturePolicy` 中：

| 方法 | 原始行为 | 补丁后 |
|---|---|---|
| `Check(string, bool)` | 受区域限制时返回 `false` 并弹出提示 | `ldc.i4.1; ret` → 恒为 `true`（允许操作） |
| `get_IsRestricted()` | 受区域限制时返回 `true` | `ldc.i4.0; ret` → 恒为 `false`（未受限） |

补丁同时将方法体头的 `codeSize` 设为 `2`，避免 CoreCLR 抛 `InvalidProgramException`。

## 🚀 使用方法

### 图形界面

1. 下载并打开 `PCLDownloadUnlock.exe`。
2. **完全退出 PCL CE**（包括系统托盘图标）。
3. 确认「目标程序」指向 `PCL2_CE_x64.exe`（支持自动检测与直接拖入窗口）。
4. 点击「应用补丁」，提示生效后即可重新启动 PCL CE 使用。

原文件会自动备份为同目录下的 `*.pclfix.bak`，随时可在界面中点击「还原备份」恢复。

### 命令行

```bat
PCLDownloadUnlock.exe --check  "D:\minecraft\PCL2_CE_x64.exe"   :: 检测状态
PCLDownloadUnlock.exe          "D:\minecraft\PCL2_CE_x64.exe"   :: 应用补丁
PCLDownloadUnlock.exe --revert "D:\minecraft\PCL2_CE_x64.exe"   :: 还原备份
PCLDownloadUnlock.exe --help
```

退出码：`0` 成功 · `1` 失败 · `2` 用法错误 · `3` 不是单文件包 · `4` 找不到补丁点 · `5` 复核失败 · `6` 文件被占用。

## 🎨 界面与主题

图形界面基于 Avalonia 12 构建：

- **标题栏与导航**：无边框圆角窗口，顶部居中三标签（解锁 / 语言 / 关于），配备平滑滑动白色选中胶囊与 CE 徽标。
- **动效与弹窗**：支持按钮按压缩放、图标回弹、刷新旋转、卡片弹簧折叠展开、页面切入位移动效与窗口内模态对话框。
- **多语言**：支持简体中文（`zh-CN`）与 English (US)（`en-US`）即时切换，无需重启，缺失键自动回退至基础语言。
- **外观与配色**：支持「跟随系统 / 浅色 / 深色」三种模式，内置龙猫蓝、天空蓝、死机蓝、HMCL 与基于 OKLCH 的自定义主题（含标题栏渐变）。

配置文件保存在 `%LOCALAPPDATA%\PCLDownloadUnlock\settings.json`。

## 🛠️ 从源码构建

```sh
dotnet restore PCLDownloadUnlock.slnx
dotnet build PCLDownloadUnlock.slnx -c Debug
dotnet publish PCLDownloadUnlock/PCLDownloadUnlock.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o out
```

### 目录结构

```text
PCLDownloadUnlock/
├─ PCLDownloadUnlock.slnx            解决方案文件
├─ Directory.Build.props             公共构建属性
├─ .editorconfig                     代码风格配置
└─ PCLDownloadUnlock/                主项目
   ├─ Program.cs / App.axaml(.cs)    应用入口、语言与主题初始化
   ├─ AppSettings.cs                 本地偏好持久化
   ├─ Cli.cs / ConsoleBridge.cs      命令行模式与控制台桥接
   ├─ Assets/Images/                 应用图标
   ├─ Core/                          Bundle 与 PE/IL 补丁引擎
   ├─ Localization/Languages/        zh-CN.axaml、en-US.axaml 语言字典
   ├─ UI/
   │  ├─ Animation/                  缓动曲线与帧驱动动画服务
   │  ├─ Controls/                   Buttons / Containers / Inputs 控件族
   │  ├─ Dialogs/                    窗口内模态对话框
   │  ├─ Localization/               Loc 扩展与资源字典后端
   │  ├─ Styles/                     全局样式与控件模板
   │  ├─ Theming/                    OKLCH 色板与主题协调器
   │  └─ Utilities/                  Shell 辅助方法
   ├─ ViewModels/                    Main / Language / About 视图模型
   └─ Views/                         MainWindow、Shell/TitleBar 与各页面
```

## ⚠️ 注意事项

- 仅适用于包含 `PCL.RestrictedFeaturePolicy` 区域限制逻辑的 PCL CE 构建，其他启动器会提示「当前文件不适用」。
- PCL CE 每次更新会覆盖原可执行文件，更新后请重新应用补丁。
- 修改后的文件哈希与官方发布物不同，部分安全软件可能会误报。
- 仅供学习研究使用，请自行承担使用风险，请勿用于商业用途。

## 🔒 许可证

本项目采用 [MITNC-1.1](LICENSE) 许可证。
