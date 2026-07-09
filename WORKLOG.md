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
- 默认 OCR 从 Windows OCR 切换为 Tesseract 5 + tessdata_fast。
- 设置页增加源语言/目标语言下拉选择。
- 添加 logo 资产与 AI 绘图提示词文档。
- 调整 OCR 模型策略：软件先启动，用户在设置页按需下载默认模型。
- 重新生成多尺寸 `.ico` 并配置为 exe / 托盘图标。
- 发布目录改为单 exe，不再额外显示 assets；托盘图标改为从 exe 内嵌资源读取。
- OCR provider 改为翻译时按当前设置动态选择，避免设置切换后仍使用旧 provider。
- 设置页模型下载改为多语言可选下载。
- 修复 Tesseract 在 .NET single-file 发布中 native loader 路径为空导致的 `TargetInvocationException`。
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
- 需要用户安装/确认 Windows Korean OCR 语言能力后验证韩语识别效果。
- 需要用户填写腾讯云 API 密钥后验证真实翻译调用。
