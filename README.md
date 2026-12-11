# Gemini娘 · Antigravity 桌宠与额度看板

Windows 透明桌宠、AI 订阅额度与工作状态联动，轻量陪伴你的开发流程。

[![版本](https://img.shields.io/badge/version-2.1.0-8b5cf6)](https://github.com/lowgun2333/gemini-chan-plugin/releases/tag/v2.1.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

## ✨ 核心特性

- **Windows 透明桌宠悬浮窗**：贴靠 Antigravity 窗口或独立显示，支持拖动、置顶、位置与大小配置。
- **15 组全身等比例动作**：覆盖问候、待机、走路、互动、睡觉等状态，动作自然连贯。
- **无缝行走与灵动尾巴**：16 帧左右对称无缝走路循环，配合 60fps 柔性 S 型真尾巴摆动。
- **实时互动动画**：头发、浮空星星与尾巴可实时互动；支持抚摸、拖拽及多种情绪反馈。
- **额度卡片**：读取官方 `agy usage` 提供的 Google AI 实时订阅额度；可选显示 DeepSeek 余额。
- **Hooks 工作状态联动**：根据 PreInvocation / Stop 状态切换桌宠提示与动作。
- **Antigravity 与 DSH 兼容**：提供 MCP 服务端、侧栏面板和独立启动方式。

## 📦 安装

### Antigravity 自定义插件市场

在 Antigravity 的自定义插件市场中添加本仓库的市场清单：

```text
https://raw.githubusercontent.com/lowgun2333/gemini-chan-plugin/main/marketplace.json
```

添加后从市场选择并安装 **Gemini娘**。市场清单会指向对应 GitHub Release，并附带发布包 SHA-256。

### 使用 `agy` 命令或 Release ZIP

可直接从 GitHub 仓库安装：

```powershell
agy plugin install https://github.com/lowgun2333/gemini-chan-plugin
```

也可以下载 [v2.1.0 Release](https://github.com/lowgun2333/gemini-chan-plugin/releases/tag/v2.1.0) 中的
`gemini-chan-plugin-v2.1.0.zip`，然后将 ZIP 路径交给 `agy`：

```powershell
agy plugin install .\gemini-chan-plugin-v2.1.0.zip
```

### DSH 社区与独立启动

本仓库的 `server.py` 是零第三方依赖的 stdio MCP 服务，可用于支持 MCP 插件的 DSH 客户端。将下列配置合并到客户端的 MCP 配置中，并把 `${PLUGIN_ROOT}` 换成解压后的仓库路径、`${PLUGIN_DATA}` 换成客户端提供的数据目录：

```json
{
  "mcpServers": {
    "gemini-chan": {
      "command": "python",
      "args": [
        "${PLUGIN_ROOT}/server.py",
        "--data-dir",
        "${PLUGIN_DATA}"
      ]
    }
  }
}
```

也可在终端独立运行 MCP 服务（需要由 MCP 客户端通过标准输入/输出通信）：

```powershell
python .\server.py --data-dir "$env:LOCALAPPDATA\gemini-chan"
```

桌宠可通过插件面板的“启动悬浮宠”操作启动；也可以在 Antigravity 中调用 `gemini_chan_control_overlay` 工具。运行 Windows 桌宠需要仓库自带的 `bin/GeminiChanOverlay.exe`。

## 🔑 可选配置

Google AI 额度通过已登录的官方 `agy` CLI 获取。若要显示 DeepSeek 余额，在启动插件前设置 API Key：

```powershell
$env:DEEPSEEK_API_KEY = "你的 DeepSeek API Key"
```

也可设置 `DEEPSEEK_MODEL` 指定显示的模型名称。未配置 Key 时，DeepSeek 卡片保持不可用，不影响 Google AI 额度与桌宠功能。

如需从 Open-LLM-VTuber 配置文件读取 Key，可显式设置 `GEMINI_CHAN_VTUBER_CONF` 为 YAML 文件路径；只有变量已设置且文件存在时才会读取。环境变量 `DEEPSEEK_API_KEY` 优先于 YAML 中的 Key。

## 🛠️ 从源码构建

### 构建 Windows 悬浮窗

在 Windows 上使用 .NET Framework 4.x 编译器：

```powershell
.\overlay\build_overlay.ps1
```

脚本会生成 `bin/GeminiChanOverlay.exe`。

### 构建侧栏 UI

```powershell
cd ui
npm ci
npm run build
```

### 生成发布包

在仓库根目录运行：

```powershell
.\scripts\build_release.ps1
```

脚本会先执行严格插件校验，再生成 `dist-release/gemini-chan-plugin-v2.1.0.zip`，并将 ZIP 的 SHA-256 写回 `marketplace.json`。为满足市场 ZIP 大小限制，发布包中的动画图集会缩放至原图的 45%；仓库中的源素材不会被修改。

## 📄 许可证

本项目采用 [MIT License](LICENSE)。

## 🔗 项目链接

- 仓库：[github.com/lowgun2333/gemini-chan-plugin](https://github.com/lowgun2333/gemini-chan-plugin)
- 作者：[lowgun2333](https://github.com/lowgun2333)
