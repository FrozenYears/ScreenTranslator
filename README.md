# ScreenTranslator

Windows 11 游戏聊天翻译工具。按快捷键截取指定屏幕区域，识别文字后翻译，结果显示在点击穿透的置顶浮层上。

**推荐用视觉大模型（方案二）**——对游戏内小字、描边字、半透明背景的效果远好于传统 OCR。

---

## 两种工作方式

| | 方案一：OCR + 翻译 | 方案二：视觉大模型（推荐） |
|---|---|---|
| 原理 | 先识别文字，再调翻译接口 | 截图直接发给视觉模型，一步输出译文 |
| 准确率 | 一般，复杂 UI 容易出错 | 好，尤其适合游戏场景 |
| 隐私 | OCR 可本地离线 | 截图上传到你配置的模型服务 |
| 适合场景 | 排查识别质量、成本敏感 | 日常使用 |

OCR provider：Tesseract（本地默认）、Windows OCR、OpenAI-compatible 视觉模型  
翻译 provider：腾讯云机器翻译、Echo（测试用）

---

## 快速上手

1. 运行 `ScreenTranslator.exe`，任务栏右下角出现托盘图标
2. 右键托盘 → **设置待翻译区域** → 框选游戏聊天窗口
3. 右键托盘 → **设置翻译显示区域** → 框选译文显示位置
4. 右键托盘 → **设置**，选择源语言和目标语言
5. 选择**方案二：大语言模型识别并翻译**，填入模型配置：
   - Base URL（如 `https://api.openai.com/v1`，也接受完整 `/chat/completions` 地址）
   - API Key
   - Model 名称
6. 保存设置
7. 进游戏后按 `Ctrl+Alt+T` 开始翻译

### 快捷键

| 功能 | 默认快捷键 |
|---|---|
| 框选待翻译区域 | `Ctrl+Alt+1` |
| 框选翻译显示区域 | `Ctrl+Alt+2` |
| 开始 / 刷新翻译 | `Ctrl+Alt+T` |
| 显示 / 隐藏浮层 | `Ctrl+Alt+H` |

---

## 安全边界

本工具只处理用户肉眼可见的屏幕像素，手动触发，不会：

- 注入 DLL 或 hook 图形 API
- 附加到游戏进程或读写游戏内存
- 抓包、读日志或访问游戏内部数据
- 模拟鼠标键盘操作

这些约束能降低风险，但不能保证每款游戏都不会误判。建议使用无边框窗口或窗口化全屏，独占全屏不在支持范围内。

---

## Tesseract OCR 模型

发布包不内置模型。使用 Tesseract 前，在设置页下载，或运行：

```powershell
.\scripts\download-tessdata.ps1 -Languages eng,kor,chi_sim,jpn
```

模型保存在用户配置目录，不写入程序目录。

---

## 诊断

视觉方案会保存最近一次实际发送给模型的图片：

```
%APPDATA%\ScreenTranslator\debug\last-vision-ocr.png
%APPDATA%\ScreenTranslator\debug\last-vision-translation.png
```

日志：

```
%APPDATA%\ScreenTranslator\logs\error.log
```

---

## 本地开发

仓库内置 `.dotnet/` SDK，不依赖全局 .NET 安装。

```powershell
.\scripts\dev-build.ps1   # 构建
.\scripts\dev-run.ps1     # 运行
```

### 打包

```powershell
.\scripts\package-win-x64.ps1
```

输出 `dist\ScreenTranslator-win-x64\ScreenTranslator.exe`，Windows x64 自包含单文件，目标机器无需安装 .NET Runtime。

### 清理

```powershell
.\scripts\clean-local.ps1           # 清理构建输出、NuGet 缓存、本地测试配置
.\scripts\clean-local.ps1 -RemoveSdk  # 同上，并删除仓库内 .dotnet/ SDK
```

---

## 许可证

MIT License
