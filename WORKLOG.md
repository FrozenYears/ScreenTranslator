# WORKLOG

## 2026-07-08

### 已完成
- 明确项目目标：Windows 11 上的轻量游戏屏幕 OCR 翻译工具。
- 明确 MVP 使用场景：Overwatch 无边框窗口/窗口化全屏，快捷键触发一次识别与翻译。
- 调研 Blizzard / Overwatch 反作弊公开资料，确认安全边界：
  - 不注入、不 hook、不附加游戏进程。
  - 不读取游戏内存、网络包或日志。
  - 不自动化输入。
  - 只处理用户可见屏幕像素。
- 确认第一版技术方向：C# / .NET 桌面应用，优先 WPF + WinForms NotifyIcon。
- 初始化 git 仓库并创建初始提交。
- 建立开源仓库基础文档与架构文档骨架。
- 安装隔离 `.dotnet/` SDK，不污染全局环境。
- 搭建 WPF/WinForms 桌面应用骨架。
- 实现托盘菜单、全局快捷键、区域选择、点击穿透浮层、配置文件读写。
- 接入 Windows OCR provider。
- 接入腾讯云机器翻译 provider。
- 添加隔离环境开发脚本。
- 添加 Windows x64 单文件打包脚本与本地临时产物清理脚本。
- 验证项目可成功构建。

### 决策
- 第一版不追求独占全屏覆盖层，优先支持无边框窗口/窗口化全屏。
- 本地 OCR 先落地可测试方案，后续支持视觉大模型模式。
- API Key 第一版保存到本地配置文件，不使用 Windows Credential Manager。
- 翻译结果显示区域与 OCR 识别区域分开配置。
- 使用独立快捷键控制：
  - 设置待翻译区域。
  - 设置翻译结果显示区域。
  - 开始/刷新翻译。
  - 显示/隐藏翻译结果。

### 待确认
- 需要用户实机验证无边框全屏游戏中的浮层可见性与点击穿透效果。
- 需要用户填写腾讯云 API 密钥后验证真实翻译调用。

## 2026-07-09

### 已完成
- 默认 OCR 从 Windows OCR 切换为 Tesseract 5 + tessdata_fast。
- 设置页增加源语言/目标语言下拉选择。
- 添加 logo 资产与 AI 绘图提示词文档。
- 调整 OCR 模型策略：软件先启动，用户在设置页按需下载默认模型。
- 重新生成多尺寸 `.ico` 并配置为 exe / 托盘图标。
- 发布目录改为单 exe，不再额外显示 assets；托盘图标改为从 exe 内嵌资源读取。
- OCR provider 改为翻译时按当前设置动态选择，避免设置切换后仍使用旧 provider。
- 设置页模型下载改为多语言可选下载。
- 修复 Tesseract 在 .NET single-file 发布中 native loader 路径为空导致的 `TargetInvocationException`。
- 增加 OCR 原文与置信度显示，便于区分 OCR 错误和翻译错误。
- 为 Tesseract 增加游戏聊天区域预处理：放大、灰度、二值化、暗底亮字反转。
- 调整 OCR 自动语言组合，避免默认混入中文模型导致韩文误识别成中文。
- 更新中文 README，补充 Tesseract 模型下载、单文件发布和 OCR 诊断说明。
- 新增后续工作交接文档，整理项目目标、关键入口、未验证风险和下一步优先级。
- 验证项目可成功构建。

### 决策
- 发布包不内置 OCR 模型，避免增大发布体积；首次使用时由用户在设置页按需下载。
- 默认使用 Tesseract，本地 Windows OCR 作为可选 provider 保留。
- 翻译浮层默认显示 OCR 原文与置信度，优先帮助定位识别问题，再判断翻译服务问题。

### 待确认
- 需要用真实游戏聊天截图验证 Tesseract 预处理参数是否适合当前字体、描边和背景透明度。
- 需要用户填写腾讯云 API 密钥后验证真实翻译调用。

## 2026-07-10

### 已完成
- 新增 `vision` OCR provider，可调用 OpenAI-compatible Chat Completions 视觉模型提取截图文字。
- 视觉 OCR 会把框选截图编码为 PNG data URL，并发送给配置的视觉模型。
- 设置页新增视觉 OCR `Endpoint/Base URL`、`API Key`、`Model` 和可编辑 Prompt。
- 增加默认视觉 OCR Prompt：只提取可见聊天文字，不翻译、不解释，保留原语言和换行。
- 强化视觉 OCR Prompt 和运行时语言约束，优先提取源语言正文，忽略网页/翻译工具 UI 标签、按钮和功能名称，避免误识别为“AI音视频翻译”等界面文字。
- 修复区域选择与截图的 DPI 坐标不一致问题：框选结果改为物理像素坐标，避免高缩放屏幕下 `CopyFromScreen` 截错区域。
- 修复浮层显示区域坐标转换，保存的物理像素区域会在显示时转换回 WPF 坐标。
- 视觉 OCR 每次调用会覆盖保存实际发送给模型的本地诊断图片：`%APPDATA%\ScreenTranslator\debug\last-vision-ocr.png`。
- 新增处理方案选择：方案一为自选 OCR + 第三方翻译接口，方案二为视觉大语言模型直接识别并翻译。
- 新增 `VisionLanguageTranslationProvider`，支持把截图直接发送到 OpenAI-compatible Chat Completions 接口并返回目标语言译文。
- 方案二的 Endpoint/API Key/Model 留空时会沿用视觉 OCR 接口配置，减少重复填写。
- 重排设置页为分区布局，突出处理方案、方案一、视觉 OCR、方案二、快捷键与路径，提升可读性。
- 经用户真实游戏场景实测，方案二“大语言模型识别并翻译”可正确识别并翻译游戏聊天内容，整体效果明显优于传统 OCR 链路，当前版本可作为实用测试版继续迭代。
- 中文 README 和交接文档补充视觉 OCR 使用方式、关键入口和待验证风险。
- 修正 README 中已删除 Logo 提示词文档的链接。
- 验证项目可成功构建。

### 决策
- 保留 Tesseract 作为默认 OCR provider，视觉模型作为可选 `vision` provider，避免默认上传截图。
- 新增独立 `Providers.VisionOcr` 配置，不复用预留的 OpenAI-compatible 翻译配置，避免 OCR 与翻译服务配置互相污染。
- Endpoint 同时兼容 Base URL 和完整 `/chat/completions` 地址；若填写 Base URL，代码自动追加 `/chat/completions`。
- 不引入新 NuGet 依赖，直接使用 `HttpClient` 和 `System.Text.Json` 调用接口。
- 保持方案一为默认处理模式，避免升级后默认上传截图到视觉大语言模型。
- 当前推荐实际使用方案二；方案一继续保留为离线/低成本/备用链路，便于在不希望截图上云或模型接口不可用时降级。

### 待确认
- 需要用真实视觉模型验证游戏聊天截图 OCR 质量、延迟、费用和 provider 兼容性。
- 需要确认常用 OpenAI-compatible 服务是否都接受 `image_url.url = data:image/png;base64,...` 的 Chat Completions 格式。
- 方案二已通过当前用户真实游戏实测；后续需要继续扩展到更多游戏、更多语言、更多 UI 背景，记录准确率、延迟和费用。
- 需要评估截图上云是否符合用户隐私预期，并在后续 UI 中给出更明确提示。
- 更新包含 DPI 修复的 exe 后，建议重新框选待翻译区域和翻译显示区域，避免旧配置坐标沿用导致区域不准。
