# ScreenTranslator

ScreenTranslator 是一个面向 Windows 11 的轻量屏幕翻译工具。它通过快捷键截取用户指定的屏幕区域，识别并翻译游戏聊天内容，再把译文显示在点击穿透的置顶浮层上。

当前版本已经在真实游戏场景中验证可用。推荐优先使用“方案二：大语言模型识别并翻译”，它对小字、描边字、半透明背景和复杂聊天 UI 的效果明显优于传统 OCR 链路。

## 功能特性

- 后台常驻，系统托盘菜单。
- 全局快捷键：
  - 设置待翻译区域。
  - 设置翻译显示区域。
  - 开始/刷新翻译。
  - 显示/隐藏翻译浮层。
- 透明置顶、点击穿透的翻译浮层。
- 两种处理方案：
  - 方案一：自选 OCR provider，再调用翻译 provider。
  - 方案二：视觉大语言模型直接识别截图并输出译文。
- OCR provider：
  - Tesseract，本地离线，默认 OCR provider。
  - Windows OCR，可选备用。
  - OpenAI-compatible 视觉模型 OCR。
- 翻译 provider：
  - 腾讯云机器翻译。
  - Echo fallback，用于流程测试。
- Windows x64 自包含单文件发布。

## 推荐方案

优先级从高到低：

1. 方案二：大语言模型识别并翻译。
   - 推荐用于真实游戏场景。
   - 截图直接发送给视觉大语言模型，由模型读取并输出目标语言译文。
   - 准确率最好，但截图会上云，取决于你配置的模型服务。

2. 方案一：`vision` OCR + 翻译 API。
   - 用视觉模型只做 OCR，再交给腾讯云等翻译接口。
   - 便于查看 OCR 原文，适合排查模型识别和翻译质量。

3. 方案一：传统 OCR + 翻译 API。
   - Tesseract 或 Windows OCR 识别，再调用翻译接口。
   - 成本低，可离线 OCR，但复杂游戏 UI 中准确率通常不如视觉模型。

## 安全边界

本项目只处理用户肉眼已经可见的屏幕像素，并由用户手动触发。项目不会：

- 注入 DLL 或 hook 图形 API。
- 附加到游戏进程。
- 读取或修改游戏内存。
- 抓取网络包、日志或内部游戏数据。
- 自动操作鼠标、键盘或游戏行为。

这些约束只能降低风险，不能保证任何第三方游戏不会误判或采取限制措施。建议使用无边框窗口或窗口化全屏；独占全屏不是当前目标。

## 使用说明

1. 运行发布包中的 `ScreenTranslator.exe`。
2. 在系统托盘找到 ScreenTranslator 图标。
3. 右键托盘图标，选择“设置待翻译区域”，框选游戏聊天区域。
4. 右键托盘图标，选择“设置翻译显示区域”，框选译文显示位置。
5. 右键托盘图标，打开“设置”。
6. 选择源语言和目标语言。
7. 推荐选择“方案二：大语言模型识别并翻译”。
8. 填写 OpenAI-compatible 视觉模型配置：
   - `Endpoint/Base URL`：例如 `https://api.openai.com/v1`，也可以填写完整 `/chat/completions` 地址。
   - `API Key`。
   - `Model`。
   - Prompt 可按需要调整。
9. 保存设置。
10. 在游戏中按 `Ctrl+Alt+T` 开始/刷新翻译。

默认快捷键：

| 功能 | 快捷键 |
|---|---|
| 设置待翻译区域 | `Ctrl+Alt+1` |
| 设置翻译显示区域 | `Ctrl+Alt+2` |
| 开始/刷新翻译 | `Ctrl+Alt+T` |
| 显示/隐藏翻译浮层 | `Ctrl+Alt+H` |

## OCR 模型

发布包不内置 Tesseract OCR 模型。若使用 Tesseract，请在设置页下载所需模型，或开发时运行：

```powershell
.\scripts\download-tessdata.ps1 -Languages eng,kor,chi_sim,jpn
```

模型会保存到用户配置目录，不会写入发布目录。

## 诊断文件

视觉相关方案会保存最近一次实际发送给模型的图片，便于确认框选区域和截图内容：

```text
%APPDATA%\ScreenTranslator\debug\last-vision-ocr.png
%APPDATA%\ScreenTranslator\debug\last-vision-translation.png
```

日志位置：

```text
%APPDATA%\ScreenTranslator\logs\error.log
```

## 本地开发

本仓库使用项目内隔离的 `.dotnet/` SDK，不要求全局安装 .NET SDK。

```powershell
.\scripts\dev-build.ps1
.\scripts\dev-run.ps1
```

## 打包

```powershell
.\scripts\package-win-x64.ps1
```

输出：

```text
dist\ScreenTranslator-win-x64\ScreenTranslator.exe
```

这是 Windows x64 自包含单文件发布，目标机器不需要额外安装 .NET Runtime。

## 清理本地产物

```powershell
.\scripts\clean-local.ps1
```

默认清理构建输出、NuGet 缓存和本地测试配置，但保留仓库内 `.dotnet/` SDK。若需要同时删除 SDK：

```powershell
.\scripts\clean-local.ps1 -RemoveSdk
```

## 许可证

MIT License
