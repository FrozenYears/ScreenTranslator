# 后续工作交接

这份文档用于把 ScreenTranslator 的当前状态交给下一个 Agent。先读本文件，再按需查看 `README.zh-CN.md`、`WORKLOG.md`、`docs/REQUIREMENTS.zh-CN.md` 和 `docs/ARCHITECTURE.zh-CN.md`。

## 当前目标

ScreenTranslator 是 Windows 11 上的轻量屏幕 OCR 翻译工具。用户在无边框窗口或窗口化全屏游戏中，通过快捷键手动触发一次截图、OCR、翻译，并把译文显示在点击穿透的置顶浮层上。

当前版本已经经过用户真实游戏场景实测：区域框选、截图、浮层显示、点击穿透和翻译链路可用。实测表现最好的路径是 `visionTranslate`，即截图直接交给视觉大语言模型识别并翻译。

项目明确不做以下行为：

- 不注入、不 hook、不附加游戏进程。
- 不读取游戏内存、网络包、日志或内部数据。
- 不自动操作鼠标键盘。
- 不追求独占全屏强覆盖层。

这些边界是核心产品约束，后续实现不要绕开。

## 当前实现状态

已完成：

- WPF + WinForms NotifyIcon 桌面应用骨架。
- 托盘菜单、全局快捷键、区域选择、点击穿透浮层。
- 配置文件读写，默认位置为 `%APPDATA%\ScreenTranslator\config.json`。
- 本地 OCR provider 抽象，当前默认使用 Tesseract。
- Windows OCR provider 仍保留为可选方案。
- 新增 `vision` OCR provider，可调用 OpenAI-compatible Chat Completions 视觉模型提取截图文字。
- 新增处理方案选择：
  - `ocrThenTranslate`：自选 OCR provider，再调用翻译 provider。
  - `visionTranslate`：截图直接交给视觉大语言模型识别并翻译；当前真实游戏实测推荐。
- 腾讯云机器翻译 provider，未配置密钥时会给出提示。
- 设置页已重排为分区布局，支持处理方案、源语言/目标语言、OCR provider、OCR 原文显示开关、视觉 OCR Endpoint/API Key/Model/Prompt、大模型识别并翻译 Prompt、腾讯云密钥和 OCR 模型下载。
- 区域选择保存的是物理像素坐标，用于 `Graphics.CopyFromScreen`；浮层显示时会转换回 WPF 坐标。
- Windows x64 自包含单文件发布脚本。
- exe 和托盘图标已使用内嵌 `.ico`，发布目录只保留单个 `ScreenTranslator.exe`。

默认配置：

- `OcrProvider = "tesseract"`
- `TranslationProvider = "tencent"`
- `ProcessingMode = "ocrThenTranslate"`
- `SourceLanguage = "ko"`
- `TargetLanguage = "zh"`
- `ShowOcrText = true`

视觉 OCR 配置默认不启用；需要用户在设置页把 OCR Provider 改为 `vision` 并填写 `Providers.VisionOcr` 相关字段。若使用推荐的 `visionTranslate` 方案，优先填写 `Providers.VisionTranslation`；该配置的 Endpoint/API Key/Model 为空时会沿用 `Providers.VisionOcr`。

## 关键代码入口

- `src/ScreenTranslator.App/App.xaml.cs`
  - 应用启动入口。
  - 设置 `ShutdownMode.OnExplicitShutdown`。
  - 创建 `ConfigurationService`、`OverlayWindow`、`AppController` 并启动托盘与快捷键。

- `src/ScreenTranslator.App/Services/AppController.cs`
  - 当前最重要的编排中心。
  - 负责设置窗口、区域选择、截图、OCR、翻译、浮层显示、退出和资源释放。
  - `TranslateAsync()` 是一次翻译流程的主入口。

- `src/ScreenTranslator.App/Views/SettingsWindow.xaml(.cs)`
  - 设置页 UI 和保存逻辑。
  - 负责 OCR 模型下载入口。
  - 注意这里直接修改传入的 `AppConfig` 实例。

- `src/ScreenTranslator.App/Providers/Ocr/TesseractOcrProvider.cs`
  - 当前默认 OCR 实现。
  - 会把截图放大 3 倍，做灰度、Otsu 阈值、暗底亮字反转，再交给 Tesseract。
  - `auto` 当前解析为 `eng+kor`，刻意没有默认混入中文，避免韩文误识别为中文。

- `src/ScreenTranslator.App/Providers/Ocr/VisionLanguageOcrProvider.cs`
  - 外接视觉模型 OCR 实现。
  - 把截图编码为 PNG data URL，发送到 OpenAI-compatible `/chat/completions`。
  - Endpoint 可填 Base URL，例如 `https://api.openai.com/v1`，代码会补 `/chat/completions`；也可填完整地址。
  - 默认 Prompt 位于 `VisionOcrProviderConfig.DefaultPrompt`，设置页可编辑。
  - 每次调用会覆盖保存实际发送给模型的诊断图片：`%APPDATA%\ScreenTranslator\debug\last-vision-ocr.png`。

- `src/ScreenTranslator.App/Providers/Translation/VisionLanguageTranslationProvider.cs`
  - 方案二的大语言模型识别并翻译实现。
  - 把截图编码为 PNG data URL，发送到 OpenAI-compatible `/chat/completions`，要求模型直接返回目标语言译文。
  - `Providers.VisionTranslation` 的 Endpoint/API Key/Model 留空时会沿用 `Providers.VisionOcr` 的对应配置。
  - 默认 Prompt 位于 `VisionTranslationProviderConfig.DefaultPrompt`，设置页可编辑。
  - 每次调用会覆盖保存诊断图片：`%APPDATA%\ScreenTranslator\debug\last-vision-translation.png`。

- `src/ScreenTranslator.App/Views/RegionSelectorWindow.xaml(.cs)`
  - 区域选择窗口。
  - `CreateRegion()` 使用 WPF `PointToScreen()` 生成物理像素坐标，避免高 DPI 缩放下截图区域偏移。

- `src/ScreenTranslator.App/Services/OcrModelService.cs`
  - Tesseract 模型管理。
  - 模型下载源是 GitHub `tesseract-ocr/tessdata_fast`。
  - 用户模型目录是 `%APPDATA%\ScreenTranslator\tessdata`。

- `src/ScreenTranslator.App/Providers/Translation/TencentTranslationProvider.cs`
  - 腾讯云机器翻译实现。
  - 使用 TC3-HMAC-SHA256 签名。
  - 网络超时 10 秒。

- `src/ScreenTranslator.App/Services/HotkeyService.cs`
  - 基于 Win32 `RegisterHotKey`。
  - 当前快捷键注册失败时静默忽略，没有 UI 错误提示。

- `src/ScreenTranslator.App/Views/OverlayWindow.xaml(.cs)`
  - 翻译结果浮层。
  - 后续调试全屏可见性、点击穿透和 DPI 行为时重点看这里。

- `scripts/package-win-x64.ps1`
  - Release 打包入口。
  - 使用仓库内 `.dotnet/`、`.nuget/`、`.appdata/`、`.localappdata/` 隔离环境。
  - 发布参数包含 `PublishSingleFile=true`、`IncludeNativeLibrariesForSelfExtract=true` 和 `IncludeAllContentForSelfExtract=true`。

## 构建和运行

本仓库使用隔离 `.dotnet/` SDK，不要求全局 .NET SDK。

常用命令：

```powershell
.\scripts\dev-build.ps1
.\scripts\dev-run.ps1
.\scripts\package-win-x64.ps1
```

发布产物：

```text
dist\ScreenTranslator-win-x64\ScreenTranslator.exe
```

发布包不内置 OCR 模型。首次使用 Tesseract 前，需要在设置页下载模型，或开发时运行：

```powershell
.\scripts\download-tessdata.ps1 -Languages eng,kor,chi_sim,jpn
```

## 已知风险和未验证点

- 无边框窗口/窗口化全屏下浮层可见性和点击穿透已通过用户真实游戏场景实测。
- 尚需用户填写腾讯云 `SecretId` / `SecretKey` 后验证真实翻译调用。
- 尚需真实游戏聊天截图验证 Tesseract 预处理参数，尤其是小字、描边、半透明背景、不同颜色队伍聊天。
- 尚需使用真实视觉模型验证 `vision` OCR provider 的识别质量、延迟、费用和不同 OpenAI-compatible 服务的兼容性。
- `visionTranslate` 方案已经通过用户真实游戏场景实测，效果优于传统 OCR 链路；后续仍可继续记录不同模型、不同语言和不同游戏 UI 下的质量、延迟与费用。
- 如果用户从旧版本升级到 DPI 修复后的版本，建议重新框选待翻译区域和翻译显示区域，避免旧配置坐标沿用导致区域不准。
- `HotkeyService` 对快捷键冲突没有明确反馈，用户可能以为保存成功但快捷键不可用。
- Tesseract 预处理当前使用 `GetPixel` / `SetPixel`，实现简单但性能一般；如果用户框选区域较大，可能需要改为 `LockBits`。
- `SettingsWindow` 会直接修改传入的配置对象。取消窗口不会保存，但某些字段如果未来改为即时绑定，要避免取消后污染运行态配置。
- 当前翻译 provider 只有腾讯云和 echo fallback，架构文档里的 OpenAI-compatible provider 尚未实现。
- 错误日志服务存在，但需要确认用户侧是否容易找到日志位置和提交问题信息。

## 建议下一步

优先级从高到低：

1. 固化推荐路径：围绕 `visionTranslate` 完善错误提示、隐私提示、默认 Prompt 和设置页说明。
2. 做多场景对比：用不同游戏、语言、背景透明度和字体颜色测试 `visionTranslate`，记录质量、延迟和费用。
3. 做备用链路验证：运行打包 exe，下载 `eng`、`kor`、`chi_sim` 模型，配置区域，填腾讯云密钥，验证 Tesseract/vision OCR + 腾讯云翻译流程。
4. 用真实截图调 Tesseract：保存几张游戏聊天区域截图，针对不同背景和字体颜色比较预处理前后 OCR 输出。
5. 补快捷键冲突反馈：`RegisterHotKey` 失败时返回错误，设置页或托盘提示用户。
6. 优化 OCR 预处理性能：如果实测卡顿，把逐像素 `GetPixel` / `SetPixel` 改成 `LockBits`。
7. 增加文本 OpenAI-compatible 翻译 provider：按现有 provider 抽象接入，设置页补 endpoint、api key、model。
8. 改善错误可诊断性：在浮层显示短错误，在日志里写完整异常和关键配置摘要，但不要记录密钥。
9. 补基础测试或可复现脚本：至少覆盖语言代码映射、腾讯云签名构造、配置损坏备份、Tesseract 模型缺失提示。

## 工作注意事项

- 继续用中文和用户沟通。
- 修改前先看现有代码风格，保持当前简洁实现，不做大重构。
- 不要引入全局安装；需要依赖时优先使用仓库隔离环境。
- 不要把 OCR 模型放进发布包，除非用户明确接受包体增大。
- 不要改变反作弊边界；任何 overlay 或截图方案都必须停留在普通用户态窗口和可见屏幕像素范围内。
- API 密钥当前保存在本地配置文件，这是已接受的一版方案；后续可选增强是 Windows Credential Manager。
- 工作完成后更新 `WORKLOG.md`，记录完成事项、决策和待确认项。
