# 架构设计

## 技术选型

第一版选择 C# / .NET 桌面应用，推荐目标框架为 `net8.0-windows10.0.19041.0`。

原因：

- Windows 11 是唯一目标平台，不需要跨平台负担。
- WPF 适合实现透明置顶浮层、区域选择窗口和设置界面。
- WinForms `NotifyIcon` 可直接用于系统托盘。
- Win32 API 可用于全局快捷键、窗口样式与点击穿透。
- 相比 Electron/Tauri，纯 .NET 桌面应用运行时更直接，常驻占用更容易控制。

项目文件将启用：

```xml
<UseWPF>true</UseWPF>
<UseWindowsForms>true</UseWindowsForms>
```

该组合符合 .NET Desktop SDK 对 WPF + WinForms interop 的当前用法。

## 模块划分

```text
ScreenTranslator.App
  App.xaml / App.xaml.cs
  MainWindow.xaml
  Views/
    SettingsWindow
    RegionSelectorWindow
    OverlayWindow
  Services/
    TrayIconService
    HotkeyService
    ScreenCaptureService
    OcrService
    TranslationService
    ConfigurationService
    LoggingService
  Providers/
    Ocr/
      IOcrProvider
      WindowsOcrProvider
      TesseractOcrProvider
      VisionLanguageOcrProvider
    Translation/
      ITranslationProvider
      TencentTranslationProvider
      OpenAiCompatibleTranslationProvider
      VisionLanguageTranslationProvider
  Models/
    AppConfig
    ScreenRegion
    HotkeyConfig
    OcrResult
    TranslationResult
```

## 运行流程

1. 应用启动后不显示主窗口，只创建托盘图标。
2. 加载本地配置文件。
3. 注册全局快捷键。
4. 用户按下“开始/刷新翻译”快捷键。
5. 截取用户配置的 OCR 区域。
6. 根据 `ProcessingMode` 选择处理路径：
   - `ocrThenTranslate`：调用当前 OCR provider 获取文本，再调用当前翻译 provider 翻译为目标语言。
   - `visionTranslate`：把截图直接发送给视觉大语言模型，由模型识别并输出目标语言译文。
7. 在用户配置的显示区域更新浮层内容。
8. 用户按下“显示/隐藏翻译结果”快捷键时切换浮层可见性。

当前真实游戏场景实测中，`visionTranslate` 对复杂聊天 UI 的效果最好，是推荐使用路径；传统 OCR 链路继续作为备用方案。

## 窗口与反作弊边界

MVP 只使用普通用户态窗口和系统截图能力：

- 透明置顶窗口：用于显示翻译结果。
- 点击穿透：通过扩展窗口样式让鼠标事件传递给游戏窗口。
- 不使用 DLL 注入。
- 不 hook DirectX / Vulkan / OpenGL。
- 不打开 Overwatch 进程句柄。
- 不读取游戏内存。

这意味着独占全屏可能无法显示浮层，MVP 明确推荐无边框窗口/窗口化全屏。

## 配置文件

配置文件默认位置：

```text
%APPDATA%\ScreenTranslator\config.json
```

第一版 API Key 保存到本地配置文件。后续可以增加 Windows Credential Manager。

配置示例：

```json
{
  "ocrRegion": { "x": 40, "y": 720, "width": 520, "height": 180 },
  "overlayRegion": { "x": 40, "y": 560, "width": 620, "height": 160 },
  "sourceLanguage": "ko",
  "targetLanguage": "zh",
  "processingMode": "visionTranslate",
  "ocrProvider": "windows",
  "translationProvider": "tencent",
  "hotkeys": {
    "selectOcrRegion": "Ctrl+Alt+1",
    "selectOverlayRegion": "Ctrl+Alt+2",
    "translate": "Ctrl+Alt+T",
    "toggleOverlay": "Ctrl+Alt+H"
  },
  "providers": {
    "tencent": {
      "secretId": "",
      "secretKey": "",
      "region": "ap-guangzhou"
    },
    "openAiCompatible": {
      "endpoint": "",
      "apiKey": "",
      "model": ""
    },
    "visionOcr": {
      "endpoint": "",
      "apiKey": "",
      "model": "",
      "prompt": ""
    },
    "visionTranslation": {
      "endpoint": "",
      "apiKey": "",
      "model": "",
      "prompt": ""
    }
  }
}
```

## 错误处理

- OCR 为空：浮层提示“未识别到文本”。
- 翻译失败：显示原文和错误摘要，详细错误写入日志。
- 视觉 OCR 或视觉翻译为空：保存最近一次发给模型的诊断图片到 `%APPDATA%\ScreenTranslator\debug\`，便于确认框选区域和截图内容。
- 快捷键冲突：设置界面提示用户更换。
- 配置损坏：备份旧配置并生成默认配置。
- OCR provider 缺少模型：提示用户下载或切换 provider。

## 性能策略

- 常驻时不进行截图、OCR 或网络请求。
- 所有重任务只在快捷键触发后执行。
- 截图 bitmap 使用后立即释放。
- 翻译请求设置超时。
- 浮层窗口复用，不重复创建。
- 托盘图标、快捷键、窗口句柄在退出时统一释放。

## 构建环境

当前机器检测到 .NET Runtime，但没有 .NET SDK。后续需要在项目目录中安装隔离 SDK，例如：

```text
.dotnet/
```

不会进行全局安装，除非用户明确同意。
