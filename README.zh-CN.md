# ScreenTranslator

ScreenTranslator 是一个面向 Windows 11 的轻量屏幕翻译工具，目标是在无边框全屏游戏中通过快捷键识别指定聊天区域的文字，并把翻译结果以点击穿透浮层显示在指定区域上方。

## 当前状态

当前版本已经完成真实游戏场景验证：在无边框窗口/窗口化全屏游戏中，区域框选、截图、点击穿透浮层和翻译流程可用。实测效果最好的路径是“方案二：大语言模型识别并翻译”，它会把框选截图直接交给视觉大语言模型读取并输出译文，尤其适合游戏聊天里的小字、描边字、半透明背景和传统 OCR 容易误识别的场景。

## 核心目标

- 后台常驻，低内存、低 CPU 占用。
- 支持托盘图标与右键菜单。
- 支持全局快捷键：
  - 设置待翻译区域。
  - 设置翻译结果显示区域。
  - 开始/刷新翻译。
  - 显示/隐藏翻译结果。
- 支持本地 OCR，默认使用 Tesseract。
- 支持外接 OpenAI-compatible 视觉模型作为 OCR provider，用于改善复杂游戏聊天截图识别效果。
- 支持两种处理方案：
  - 方案一：自选 OCR provider，再交给第三方翻译接口。
  - 方案二：由视觉大语言模型直接识别截图并输出译文；当前实测推荐。
- 支持配置翻译服务，当前已接入腾讯云机器翻译。
- 不注入、不 hook、不读取游戏进程内存、不自动操作输入设备，尽量降低与游戏反作弊冲突的风险。

## 反作弊边界

本项目只处理用户肉眼已经可见的屏幕像素，并由用户手动触发。项目不会：

- 注入 DLL 或 hook 图形 API。
- 附加到游戏进程。
- 读取或修改游戏内存。
- 抓取网络包、日志或内部游戏数据。
- 自动操作鼠标、键盘或游戏行为。

这些约束只能降低风险，不能保证任何第三方游戏不会误判或采取限制措施。

## 推荐运行模式

第一版优先支持无边框窗口/窗口化全屏。独占全屏覆盖层通常需要更激进的 overlay 技术，风险和维护成本都更高，暂不作为 MVP 目标。

## 本地开发

本仓库使用项目内隔离的 `.dotnet/` SDK，不要求全局安装 .NET SDK。

```powershell
.\scripts\dev-build.ps1
.\scripts\dev-run.ps1
```

## 打包 exe

```powershell
.\scripts\package-win-x64.ps1
```

打包产物：

```text
dist\ScreenTranslator-win-x64\ScreenTranslator.exe
```

这是 Windows x64 自包含单文件发布，目标机器不需要额外安装 .NET Runtime。应用图标已嵌入 exe；默认 OCR 使用 Tesseract，但发布包不会预置 OCR 模型，首次使用时请在设置页下载所需模型。Tesseract 依赖会在首次运行时由 .NET 单文件运行时自动解压到系统缓存目录。

## 使用方式

1. 运行 `dist\ScreenTranslator-win-x64\ScreenTranslator.exe`。
2. 在系统托盘找到 ScreenTranslator 图标。
3. 右键托盘图标，选择“设置待翻译区域”，框选游戏聊天区域。
4. 右键托盘图标，选择“设置翻译显示区域”，框选翻译结果要显示的位置。
5. 右键“设置”，选择处理方案、源语言和目标语言。
6. 使用方案一时，在 OCR 区域选择 OCR Provider；如果使用 Tesseract，勾选需要的模型并点击“下载所选模型”。
7. 使用方案一且 OCR Provider 为 `vision` 时，填写“视觉 OCR 接口”的 OpenAI-compatible `Endpoint/Base URL`、`API Key`、`Model`，并按需调整 OCR Prompt。
8. 使用方案一时，填写腾讯云翻译 `SecretId` / `SecretKey`。
9. 推荐使用方案二：填写“大语言模型识别并翻译”的接口配置和 Prompt；Endpoint/API Key/Model 留空时会沿用“视觉 OCR 接口”的对应配置。
10. 游戏建议使用无边框窗口/窗口化全屏。
11. 使用默认快捷键：
   - `Ctrl+Alt+1`：设置待翻译区域。
   - `Ctrl+Alt+2`：设置翻译显示区域。
   - `Ctrl+Alt+T`：开始/刷新翻译。
   - `Ctrl+Alt+H`：显示/隐藏翻译结果。

默认 OCR 使用 Tesseract，不依赖 Windows 自带 OCR。设置页已提供常用语言模型下载；开发时也可以运行：

```powershell
.\scripts\download-tessdata.ps1 -Languages eng,kor,chi_sim,jpn
```

也可以在设置中切换到 Windows OCR；但识别韩语前，需要先在 Windows 设置中安装 Korean 语言/OCR 能力。

默认会在翻译浮层中显示 OCR 原文与置信度。若翻译结果很奇怪，优先检查 OCR 原文；如果 OCR 原文已经不对，应重新框选更干净的聊天文字区域，或尝试只选择明确的源语言，例如“韩语”。

视觉 OCR 会把用户框选区域截图编码为 PNG data URL，并发送到兼容 OpenAI Chat Completions 的接口。Endpoint 可以填写类似 `https://api.openai.com/v1` 的 Base URL，也可以填写完整的 `/chat/completions` 地址。默认 Prompt 只要求模型提取可见聊天文字，不翻译、不解释；该 Prompt 可在设置页直接编辑。

方案二会把截图直接发送给视觉大语言模型，并要求模型输出目标语言译文。该方案会跳过传统 OCR 和腾讯云翻译，适合 Tesseract 或 Windows OCR 对复杂背景、小字、描边文字识别不稳定的场景。经当前实测，方案二在真实游戏聊天翻译中的效果最好，是当前推荐方案。

视觉相关方案会保存最近一次实际发送给模型的诊断图片，便于排查框选区域或截图问题：

```text
%APPDATA%\ScreenTranslator\debug\last-vision-ocr.png
%APPDATA%\ScreenTranslator\debug\last-vision-translation.png
```

## 清理本地临时产物

```powershell
.\scripts\clean-local.ps1
```

默认会删除构建输出、NuGet 缓存和本地测试配置，但保留 `.dotnet/` 隔离 SDK，方便之后继续构建。若确实要连 SDK 一起删除：

```powershell
.\scripts\clean-local.ps1 -RemoveSdk
```

## 文档

- [需求说明](docs/REQUIREMENTS.zh-CN.md)
- [架构设计](docs/ARCHITECTURE.zh-CN.md)
- [后续工作交接](docs/HANDOFF.zh-CN.md)
- [工作日志](WORKLOG.md)
