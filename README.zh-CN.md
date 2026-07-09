# ScreenTranslator

ScreenTranslator 是一个面向 Windows 11 的轻量屏幕翻译工具，目标是在无边框全屏游戏中通过快捷键识别指定聊天区域的文字，并把翻译结果以点击穿透浮层显示在指定区域上方。

当前项目处于需求与架构落地阶段。

## 核心目标

- 后台常驻，低内存、低 CPU 占用。
- 支持托盘图标与右键菜单。
- 支持全局快捷键：
  - 设置待翻译区域。
  - 设置翻译结果显示区域。
  - 开始/刷新翻译。
  - 显示/隐藏翻译结果。
- 支持本地 OCR，并为后续视觉大模型 OCR/翻译预留选择项。
- 支持配置翻译服务，首批优先考虑腾讯云机器翻译与 OpenAI-compatible API。
- 不注入、不 hook、不读取游戏进程内存、不自动操作输入设备，尽量降低与游戏反作弊冲突的风险。

## 反作弊边界

本项目只处理用户肉眼已经可见的屏幕像素，并由用户手动触发。项目不会：

- 注入 DLL 或 hook 图形 API。
- 附加到游戏进程。
- 读取或修改游戏内存。
- 抓取网络包、日志或内部游戏数据。
- 自动操作鼠标、键盘或游戏行为。

重要说明：这些约束只能降低风险，不能保证任何第三方游戏不会误判或采取限制措施。

## 当前推荐运行模式

第一版优先支持无边框窗口/窗口化全屏。独占全屏覆盖层通常需要更激进的 overlay 技术，风险和维护成本都更高，暂不作为 MVP 目标。

## 开发状态

详见 [WORKLOG.md](WORKLOG.md) 与 [docs/ARCHITECTURE.zh-CN.md](docs/ARCHITECTURE.zh-CN.md)。

## 本地开发

本仓库使用项目内隔离的 `.dotnet/` SDK，不要求全局安装 .NET SDK。

```powershell
.\scripts\dev-build.ps1
.\scripts\dev-run.ps1
```

首次运行后，开发环境配置文件会写入 `.appdata\ScreenTranslator\config.json`。

## 打包 exe

```powershell
.\scripts\package-win-x64.ps1
```

打包产物：

```text
dist\ScreenTranslator-win-x64\ScreenTranslator.exe
```

这是 Windows x64 自包含发布，目标机器不需要额外安装 .NET Runtime。默认 OCR 使用 Tesseract，因此发布目录中会同时包含 `tessdata` 语言模型文件夹。

## 使用方式

1. 运行 `dist\ScreenTranslator-win-x64\ScreenTranslator.exe`。
2. 在系统托盘找到 ScreenTranslator 图标。
3. 右键托盘图标，先选择“设置待翻译区域”，框选游戏聊天区域。
4. 右键托盘图标，选择“设置翻译显示区域”，框选翻译结果要显示的位置。
5. 右键“设置”，通过下拉框选择源语言和目标语言，填写腾讯云翻译 `SecretId` / `SecretKey`，保存。
6. 游戏建议使用无边框窗口/窗口化全屏。
7. 默认快捷键：
   - `Ctrl+Alt+1`：设置待翻译区域。
   - `Ctrl+Alt+2`：设置翻译显示区域。
   - `Ctrl+Alt+T`：开始/刷新翻译。
   - `Ctrl+Alt+H`：显示/隐藏翻译结果。

默认 OCR 使用 Tesseract，不依赖 Windows 自带 OCR。首次打包会下载 `eng`、`kor`、`chi_sim` 三个轻量模型；需要更多语言时可以运行：

```powershell
.\scripts\download-tessdata.ps1 -Languages eng,kor,chi_sim,jpn
```

可选切换到 Windows OCR，但识别韩语前需要先在 Windows 设置中安装 Korean 语言/OCR 能力。

## 清理本地临时产物

```powershell
.\scripts\clean-local.ps1
```

默认会删除构建输出、NuGet 缓存和本地测试配置，但保留 `.dotnet/` 隔离 SDK，方便之后继续构建。若确实要连 SDK 一起删除：

```powershell
.\scripts\clean-local.ps1 -RemoveSdk
```
