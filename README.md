# VibeController

<div align="center">

**把 Xbox / PS5 手柄和 TCL 遥控器变成 Windows 应用的轻量控制器。**<br>
**Turn Xbox / PS5 controllers and a TCL remote into lightweight controls for Windows apps.**

[![CI](https://github.com/Mrjie7205/VibeController/actions/workflows/ci.yml/badge.svg)](https://github.com/Mrjie7205/VibeController/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/Mrjie7205/VibeController)](https://github.com/Mrjie7205/VibeController/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-111111.svg)](LICENSE)

[简体中文](#简体中文) · [English](#english)

</div>

![VibeController Xbox dashboard](docs/assets/screenshots/dashboard-xbox.png)

<a id="简体中文"></a>

## 简体中文

VibeController 是一款面向 Windows 的开源桌面工具。它读取 Xbox Series X|S、PS5 DualSense 或 TCL BT_RC901A_B1 的输入，再将按键、摇杆和触控板转换为 键盘快捷键、鼠标事件或窗口激活操作。它不会接管语音识别：听写仍由 Codex 桌面端和电脑麦克风完成。

### 功能亮点

- 支持 Xbox Wireless Controller（XInput，控制器 1–4）和 PS5 DualSense（USB / 蓝牙 HID）。
- 实验性支持 TCL BT_RC901A_B1：固件 `V1.0.192.6` 已完成 22 个非电源键实机验收，默认自动识别；高级学习模式用于兼容其他固件。
- 一套全局映射，可按前台进程覆盖个别按键。支持录制单键和组合键，以及激活正在运行的窗口。
- 左摇杆移动鼠标，扳机键点击；DualSense 触控板移动鼠标，按下执行左键单击。
- Xbox 与 DualSense 摇杆都按运行帧持续输出，按住移动时不会因 HID 报告抖动阈值而断续。
- 右摇杆模拟方向键，可按住连续移动输入框光标。
- 设置页可检查 Windows 默认录音端点，并提示 DualSense 麦克风是否实际暴露给系统。
- 可选的 Codex Hook 状态桥接：DualSense 灯条用蓝色、琥珀色和绿色表示工作中、等待操作和已完成。
- 本地 JSON 配置、系统托盘、自动重连和开机启动选项。

### TCL RC901A 实验性支持

当前源码包含 BT_RC901A_B1 的专用输入后端、设备切换界面、遥控器示意图、默认动作配置和原始数据检查器；已发布的 v1.1.0 二进制尚不包含该功能。固件 `V1.0.192.6` 的方向、确认、返回、菜单、音量、彩色键、应用键、麦克风键和三个侧键等 22 个非电源键已经过实体遥控器逐键验证，连接后会自动加载默认按键表，无需逐键学习。学习模式保留在高级兼容区域，用于固件差异或用户主动覆盖。

Windows 可能为该遥控器显示“驱动程序错误”。已确认这是 Windows 通用 BLE HID 驱动无法解析遥控器固件中的 HID 报告描述符，不代表整个蓝牙设备不可用。实验分支使用只绑定该型号精确硬件 ID 的兼容驱动修复描述符并采集输入；应用优先读取驱动快照，在 HID 设备栈拦截私有请求时使用同一驱动写出的只读兼容快照。直接 BLE 检查器仍保留作诊断；专用驱动不可用时，运行时仅回退到 Windows 实际提供的标准按键输入。

如果 Windows 显示“已配对”但 VibeController 报告 `Unreachable`，通常是电脑与遥控器保存的绑定密钥不同步：先在 Windows 蓝牙设置中删除 `BT_RC901A_B1`，再靠近电脑同时长按方向键中央的 `OK + 返回键` 约 5 秒并重新配对。完整步骤和安全采集规则见 [RC901A BLE 采集指南](docs/testing/RC901A-BLE-CAPTURE.md)。

专用驱动仅绑定 VID `0416`、PID `0301`、修订版 `0003`，不会影响 Xbox、DualSense 或通用 HID 设备，也不会写入 TCL 厂商特征或 DFU 服务。Mic 键可映射为 Codex 原生听写快捷键，但遥控器麦克风音频尚未接入；电源键为避免系统级副作用，当前不捕获也不映射。开发驱动仍为临时测试签名，尚未进入面向普通用户的 Release；正式发布需要 Microsoft attestation 或等效生产签名。

| PS5 DualSense | 按键映射 |
| --- | --- |
| ![PS5 dashboard](docs/assets/screenshots/dashboard-ps5.png) | ![Mapping editor](docs/assets/screenshots/mapping.png) |

### 下载与安装

要求：Windows 10 22H2 或 Windows 11，x64。发布包已包含 .NET 运行时，但仍需要 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)；Windows 11 通常已预装。

1. 从 [Releases](https://github.com/Mrjie7205/VibeController/releases/latest) 下载 `VibeController-v1.1.0-win-x64.zip` 和同名 `.sha256` 文件。
2. 可选但推荐：执行 `Get-FileHash .\VibeController-v1.1.0-win-x64.zip -Algorithm SHA256`，与校验文件比较。
3. 完整解压 ZIP，不要直接在压缩包内运行。
4. 在 Windows 中通过蓝牙、USB 或 Xbox Wireless Adapter 连接手柄。
5. 运行 `VibeController.App.exe`，在“设置”中选择 Xbox 或 PS5，再用“测试输入”确认按键。TCL RC901A 当前需从源码构建实验分支。
6. 退出测试模式前，先确认映射的适用范围。下文描述当前源码，旧版发行包请参阅随附说明。

当前二进制尚未进行代码签名，因此 Windows SmartScreen 可能显示警告。请只从本仓库 Release 下载并核对 SHA-256。

### 全局映射与应用覆盖

全局按键会作用于任意前台窗口。选择按键，直接录入单键或组合键，或选择鼠标操作、激活窗口、不执行操作。录制期间临时捕获键盘，按 Esc 取消。修改即时生效并自动保存。语音热键需要和听写软件中设置的按键一致；本工具不读取或跟踪其他应用的快捷键。

只想在某个应用里改变一个按键时，点击“添加应用”，输入任务管理器中的进程名（例如 `notepad.exe`），再修改该键。未覆盖的按键继续跟随全局设置。“不执行操作”只在该应用中禁用此键，“恢复全局”则删除覆盖。只在特定应用生效的快捷键，可先在全局设为“不执行操作”。[默认映射](src/VibeController.Core/Mapping/DefaultProfileFactory.cs)和[输入限制](src/VibeController.Core/Mapping/MappingEngine.cs)以源码为准。

升级时，[迁移逻辑](src/VibeController.Infrastructure/Settings/JsonSettingsStore.cs)保留旧全局配置，或将原先受前台限制的按键放在对应进程下。原有应用命令按已知默认键转换；无已知键位的命令回退到基础映射。请检查原先在客户端自定义的快捷键并重新录入，尤其是听写与推理强度。

### 听写麦克风与 DualSense 状态灯

设置页的“听写与状态灯”区域会列出 Windows 当前默认录音端点，并检查活动录音设备中是否存在 DualSense / Wireless Controller。该检测只读取设备 ID 和显示名称，不打开麦克风、不录音；真正的语音识别仍由 Codex 原生听写完成。标准蓝牙连接通常不会向 Windows 暴露 DualSense 麦克风，此时请使用电脑麦克风，或改用能暴露该音频端点的有线连接。

“使用 DualSense 灯条显示 Codex 状态”默认关闭。开启并保存后，VibeController 会把自己的命令处理器合并到 `$CODEX_HOME\hooks.json`；未设置 `CODEX_HOME` 时使用 `%USERPROFILE%\.codex\hooks.json`。首次修改已有文件时会保留 `hooks.json.vibecontroller.bak`：

| 灯条 | Codex 状态 |
| --- | --- |
| 蓝色 | 正在处理任务 |
| 琥珀色 | 等待权限或用户操作 |
| 绿色（8 秒） | 本轮任务已完成 |
| 暗蓝 | 空闲 |

首次触发非托管 Hook 时，Codex 可能要求信任配置。关闭该开关会只移除 VibeController 自己的处理器，不改动其他 Hook。Hook 状态文件只保存会话 ID、工作目录、状态和时间戳，不保存提示词、回复或工具输入输出。

### 工作原理

```text
Xbox XInput / DualSense HID / RC901A exact-device driver
          ↓
统一的手柄输入事件
          ↓
前台进程覆盖 → 未覆盖时使用全局映射
          ↓
Windows 键盘 / 鼠标 / 窗口操作
```

这是 Windows 输入映射工具，不依赖 Codex 私有 API。设置保存于 `%LOCALAPPDATA%\VibeController\settings.json`。应用只枚举 Windows 录音端点的名称，不打开麦克风、不录音，也不读取或保存 Codex 对话文本。只有用户主动开启状态灯功能时，应用才会安装上述 Codex Hook。

### 从源码构建

需要 .NET SDK `8.0.423`（或 `global.json` 允许的兼容补丁版本）、Node.js 20+ 和 npm。

```powershell
git clone https://github.com/Mrjie7205/VibeController.git
cd VibeController
npm ci --prefix frontend
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

自包含输出位于 `artifacts\win-x64`。生成与官方 Release 相同结构的 ZIP：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\package-release.ps1 -Version 1.1.0
powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test-release.ps1 -Version 1.1.0
```

架构、开发约定和 PR 要求见 [CONTRIBUTING.md](CONTRIBUTING.md)。实体设备测试见 [硬件验收清单](docs/testing/hardware-checklist.md)。

### 当前限制与路线图

- 仅支持 Windows x64；暂未提供安装器、自动更新或代码签名。
- Xbox 走 XInput；部分系统保留键（如 Guide）不作为核心输入。
- DualSense 的 USB/蓝牙报告解析和触控板行为已有自动化测试，但不同固件与蓝牙适配器仍需要更多实体设备反馈。
- DualSense 灯条的 USB/蓝牙输出报告与 CRC 已有自动化测试；不同固件、蓝牙栈以及共享 HID 写权限仍需按硬件清单验收。
- 普通 DualSense 蓝牙配对通常只提供手柄 HID，不提供麦克风音频端点；VibeController 不尝试绕过 Windows 的音频设备能力。
- RC901A 的 22 个非电源键已在固件 `V1.0.192.6` 上完成实机验证；其他固件仍可能需要高级学习模式。专用驱动尚未取得生产签名，因此不会随当前 Release 分发。
- 未来计划包括配置档案、组合/长按动作以及更多通用 HID 设备。

### 许可证与声明

源代码以 [MIT License](LICENSE) 发布。控制器图片、商标和第三方材料的权利说明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。VibeController 是非官方社区项目，与 OpenAI、Microsoft 或 Sony 无隶属、赞助或背书关系。

---

<a id="english"></a>

## English

VibeController is an open-source Windows desktop utility that turns input from Xbox Series X|S, PS5 DualSense, or TCL BT_RC901A_B1 into keyboard shortcuts, mouse events, and window activation. It does not perform speech recognition itself: dictation remains entirely inside the Codex desktop app and uses your computer's microphone.

### Highlights

- Xbox Wireless Controller support through XInput (controller slots 1–4).
- PS5 DualSense support through native Windows USB/Bluetooth HID, including the touchpad.
- Experimental TCL BT_RC901A_B1 support with a hardware-verified 22-button profile for firmware `V1.0.192.6`; advanced learning remains available for other firmware.
- Record a key or combination, bind a mouse action, or focus an existing window. One global mapping supports per-process overrides.
- Left stick mouse movement, trigger clicks, right-stick arrow-key repeat, and DualSense touchpad mouse control.
- Continuous per-frame stick output for both Xbox and DualSense, avoiding choppy held movement caused by HID jitter thresholds.
- A read-only Settings check for the Windows default recording endpoint and whether a DualSense microphone endpoint is actually exposed.
- Optional Codex Hook status bridging to the DualSense lightbar: blue for working, amber for attention, and green for completion.
- Pause and non-injecting input-test modes.
- Local JSON settings, system tray behavior, device reconnect, and optional start with Windows.

### Experimental TCL RC901A support

The current source tree includes a dedicated BT_RC901A_B1 input backend, device picker, remote visual, default action profile, and raw-notification inspector. The published v1.1.0 binaries do not include it yet. Twenty-two non-power buttons—including navigation, OK, Back, Menu, volume, color, app, microphone, and the three side buttons—were physically verified on firmware `V1.0.192.6`. That profile loads automatically; per-button learning is now an advanced compatibility override for firmware variants.

Windows may show “Driver error” for this remote. Hardware probing confirmed that the generic BLE HID child driver rejects the firmware's HID report descriptor; that does not make the complete BLE device unusable. The experimental branch uses an exact-hardware-ID compatibility driver to repair the descriptor and capture input. The app prefers the driver's private snapshot interface and uses the same driver's read-only compatibility snapshot when the HID stack blocks private requests. Direct BLE inspection remains available for diagnostics; when the driver channel is unavailable, the runtime falls back only to standard key input that Windows actually exposes.

If Windows says the remote is paired while VibeController reports `Unreachable`, remove `BT_RC901A_B1` from Windows Bluetooth settings, hold the center D-pad `OK + Back` buttons near the computer for about five seconds, and pair it again. This repairs stale bond keys. See the [RC901A BLE capture guide](docs/testing/RC901A-BLE-CAPTURE.md) for the full safe workflow.

The driver binds only VID `0416`, PID `0301`, revision `0003`; it does not affect Xbox, DualSense, or generic HID devices and never writes TCL vendor characteristics or the DFU service. The Mic button can trigger Codex native dictation, but remote microphone audio is not supported. The Power button is intentionally neither captured nor mapped. The development package is temporarily test-signed and is not ready for end-user distribution; a public release needs Microsoft attestation or equivalent production signing.

### Download and install

Requirements: Windows 10 22H2 or Windows 11, x64. The release is self-contained and does not require a separate .NET runtime, but it still requires [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/), which is normally present on Windows 11.

1. Download `VibeController-v1.1.0-win-x64.zip` and its `.sha256` file from [Releases](https://github.com/Mrjie7205/VibeController/releases/latest).
2. Optionally verify it with `Get-FileHash .\VibeController-v1.1.0-win-x64.zip -Algorithm SHA256`.
3. Extract the complete archive; do not run the app from inside the ZIP.
4. Pair or connect the controller through Bluetooth, USB, or Xbox Wireless Adapter.
5. Run `VibeController.App.exe`, choose Xbox or PS5 in Settings, and confirm inputs in Test Input mode. TCL RC901A currently requires a source build of the experimental branch.
6. Review the mapping scope before leaving Test Input. The following sections describe current source; for older releases see the bundled instructions.

The v1.1.0 binaries are currently unsigned, so Windows SmartScreen may warn. Download only from this repository's Release page and verify the SHA-256 checksum.

### Global mapping and app overrides

Global bindings apply to every foreground window. Record a key or combination directly (Esc cancels), pick a mouse action, focus a running process, or select None. Changes apply and save automatically. Match your voice shortcut to your dictation software; VibeController does not read or track other apps’ shortcuts.

To change one binding in a specific application, add its process name (e.g. `notepad.exe`) and edit that key. All other keys inherit the [global mapping](src/VibeController.Core/Mapping/DefaultProfileFactory.cs). None disables a key in that app; restoring inheritance removes the override. For app-only actions, leave the global key unassigned.

[Migration](src/VibeController.Infrastructure/Settings/JsonSettingsStore.cs) retains global bindings or scopes previously guarded bindings to the corresponding process. Legacy commands use known default shortcuts or fall back to the base mapping. Review and re-record client-specific custom shortcuts, especially dictation and reasoning controls.

### Dictation microphone and DualSense status light

The “Dictation & status light” card in Settings reports the current Windows default recording endpoint and checks active endpoints for a DualSense / Wireless Controller microphone. This is metadata-only detection: VibeController does not open or record from the microphone. Codex native dictation still performs all speech recognition. A standard Bluetooth controller connection normally does not expose the DualSense microphone to Windows, so use the computer microphone or a wired mode that exposes the audio endpoint.

“Use the DualSense lightbar for Codex status” is off by default. When explicitly enabled and saved, VibeController merges its command handlers into `$CODEX_HOME\hooks.json`, falling back to `%USERPROFILE%\.codex\hooks.json` when `CODEX_HOME` is unset, and preserves an existing file once as `hooks.json.vibecontroller.bak`.

| Lightbar | Codex state |
| --- | --- |
| Blue | Working |
| Amber | Waiting for permission or user action |
| Green for 8 seconds | Turn completed |
| Dim blue | Idle |

Codex may ask you to trust a non-managed Hook the first time it runs. Turning the option off removes only VibeController's handlers. The bridge state stores only session ID, working directory, state, and timestamp—never prompts, responses, or tool input/output.

### How it works, privacy, and safety

VibeController normalizes XInput/HID reports, checks for overrides by foreground process, falls back to the global mapping, and injects ordinary Windows keyboard/mouse input. It does not use a private Codex API.

Settings stay in `%LOCALAPPDATA%\VibeController\settings.json`. VibeController only enumerates recording-endpoint names; it does not open the microphone, record audio, or read/store Codex conversation text. It installs the Codex Hook only after the user explicitly enables the status-light option.

### Build from source

Install .NET SDK `8.0.423` (or a compatible patch allowed by `global.json`), Node.js 20+, and npm.

```powershell
git clone https://github.com/Mrjie7205/VibeController.git
cd VibeController
npm ci --prefix frontend
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

The self-contained publish output is written to `artifacts\win-x64`. To create the distributable ZIP and checksum:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\package-release.ps1 -Version 1.1.0
powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test-release.ps1 -Version 1.1.0
```

See [CONTRIBUTING.md](CONTRIBUTING.md) for architecture and pull-request guidance, and the [hardware checklist](docs/testing/hardware-checklist.md) for physical-device validation.

### Limitations and roadmap

- Windows x64 only; no installer, automatic updater, or code-signing certificate yet.
- Xbox uses XInput, so OS-reserved buttons such as Guide are not core inputs.
- DualSense USB/Bluetooth parsing and touchpad behavior are covered by automated tests, while more real-world firmware and adapter reports are welcome.
- DualSense USB/Bluetooth lightbar packets and Bluetooth CRC are covered by automated tests, but firmware, Bluetooth stacks, and shared HID write access still require physical-device acceptance.
- Standard DualSense Bluetooth pairing normally exposes controller HID only, not its microphone audio endpoint; VibeController does not bypass Windows audio-device capabilities.
- RC901A's 22 non-power buttons are physically verified on firmware `V1.0.192.6`; other firmware may still require advanced learning. The dedicated driver is not included in current releases until production signing is available.
- Planned directions include profiles, chord/hold actions, and additional generic HID devices.

### License and notice

Source code is available under the [MIT License](LICENSE). See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for controller imagery, trademarks, and dependency notices. VibeController is an unofficial community project and is not affiliated with, sponsored by, or endorsed by OpenAI, Microsoft, or Sony.
