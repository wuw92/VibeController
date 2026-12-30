# VibeController v1.2.0 Quick Start / 快速开始

## 简体中文

1. **完整解压**本 ZIP，不要在压缩包预览窗口中直接运行。
2. Windows 10/11 x64 需要 Microsoft Edge WebView2 Runtime；Windows 11 通常已经安装。
3. 通过蓝牙、USB 或 Xbox Wireless Adapter 连接 Xbox Series X|S 手柄；DualSense 支持 USB 或蓝牙。
4. 运行 `VibeController.App.exe`。当前程序未签名，如 SmartScreen 警告，请先确认文件来自官方 GitHub Release，并核对 SHA-256。
5. 在“设置”中选择设备类型，回到“状态”点击“测试输入”确认按键和摇杆；测试模式不会注入键鼠事件。
6. 在“映射”中直接编辑全局基础映射（按下手柄按键或点击首页手柄图可直接定位按键）。录制快捷键时应用会自动拦截全局热键，避免误触发后台语音工具；需要针对特定应用修改个别按键时，通过“适用范围 → 添加应用”仅覆盖差异按键即可。
7. 如使用 PS5 DualSense 并希望用灯条显示 Codex 状态，可在“设置”中开启对应开关。Codex 首次运行非托管 Hook 时可能要求信任；蓝色表示工作中、琥珀色表示等待操作、绿色表示完成。

关闭窗口会最小化到系统托盘；右键托盘图标可查看当前生效映射层、暂停/启用映射或彻底退出。设置保存在 `%LOCALAPPDATA%\VibeController\settings.json`，旧版配置会在首次启动时自动迁移。

校验下载文件：

```powershell
Get-FileHash .\VibeController-v1.2.0-win-x64.zip -Algorithm SHA256
Get-Content .\VibeController-v1.2.0-win-x64.zip.sha256
```

## English

1. **Extract the complete ZIP**. Do not launch the app from an archive preview.
2. Windows 10/11 x64 requires Microsoft Edge WebView2 Runtime; it is normally installed on Windows 11.
3. Connect an Xbox Series X|S controller over Bluetooth, USB, or Xbox Wireless Adapter. DualSense supports USB or Bluetooth.
4. Run `VibeController.App.exe`. The binary is unsigned; if SmartScreen warns, verify that it came from the official GitHub Release and compare its SHA-256.
5. Select your device type in Settings, then use Test Input on the Status page to verify buttons and sticks without injecting keyboard or mouse events.
6. Edit your global bindings on the Mapping page (press a controller button or click a hotspot on the Status graphic to jump straight to that control). Shortcut recording temporarily intercepts global hotkeys via `WH_KEYBOARD_LL`; use Scope → Add App to override individual keys per foreground process.
7. For PS5 DualSense users, optional Codex lightbar feedback can be enabled in Settings. Blue means working, amber means attention, and green means completed.

Closing the window minimizes it to the system tray; right-click the tray icon to inspect the active scope, pause/resume mapping, or exit. Settings live at `%LOCALAPPDATA%\VibeController\settings.json` and legacy v1 settings are migrated automatically on load.
