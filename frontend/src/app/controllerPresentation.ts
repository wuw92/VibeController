import type { ControllerType } from "./types";

export const rc901aPairingInstruction =
  "配对时，同时按住方向键中央 OK + 返回键约 5 秒。";

export type ControlGroup = "primary" | "directional" | "extra";

export const controlGroupLabels: Record<ControlGroup, string> = {
  primary: "主要按键",
  directional: "方向与摇杆",
  extra: "其他与扩展",
};

export interface ControllerControlPresentation {
  key: string;
  label: string;
  keycap: string;
  group: ControlGroup;
}

export interface ControllerPresentation {
  name: string;
  statusName: string;
  connectedLabel: string;
  waitingName: string;
  subtitle: string;
  controls: readonly ControllerControlPresentation[];
}

const commonDirectionalControls: readonly ControllerControlPresentation[] = [
  { key: "dPadUp", label: "方向键上", keycap: "D↑", group: "directional" },
  { key: "dPadDown", label: "方向键下", keycap: "D↓", group: "directional" },
  { key: "dPadLeft", label: "方向键左", keycap: "D←", group: "directional" },
  { key: "dPadRight", label: "方向键右", keycap: "D→", group: "directional" },
  { key: "leftStickX", label: "左摇杆横轴", keycap: "LS↔", group: "directional" },
  { key: "leftStickY", label: "左摇杆纵轴", keycap: "LS↕", group: "directional" },
  { key: "rightStickLeft", label: "右摇杆左", keycap: "RS←", group: "directional" },
  { key: "rightStickRight", label: "右摇杆右", keycap: "RS→", group: "directional" },
  { key: "rightStickUp", label: "右摇杆上", keycap: "RS↑", group: "directional" },
  { key: "rightStickDown", label: "右摇杆下", keycap: "RS↓", group: "directional" },
];

const xbox: ControllerPresentation = {
  name: "Xbox Wireless Controller",
  statusName: "Xbox 手柄",
  connectedLabel: "Xbox 手柄已连接",
  waitingName: "Xbox 手柄",
  subtitle: "使用 Xbox 手柄操作当前窗口。",
  controls: [
    { key: "x", label: "X 按键", keycap: "X", group: "primary" },
    { key: "a", label: "A 按键", keycap: "A", group: "primary" },
    { key: "b", label: "B 按键", keycap: "B", group: "primary" },
    { key: "y", label: "Y 按键", keycap: "Y", group: "primary" },
    { key: "menu", label: "菜单键", keycap: "☰", group: "primary" },
    { key: "leftShoulder", label: "LB", keycap: "LB", group: "primary" },
    { key: "rightShoulder", label: "RB", keycap: "RB", group: "primary" },
    { key: "leftTrigger", label: "LT", keycap: "LT", group: "primary" },
    { key: "rightTrigger", label: "RT", keycap: "RT", group: "primary" },
    ...commonDirectionalControls,
    { key: "view", label: "View", keycap: "View", group: "extra" },
    { key: "leftStickButton", label: "L3", keycap: "L3", group: "extra" },
    { key: "rightStickButton", label: "R3", keycap: "R3", group: "extra" },
  ],
};

const playStation5: ControllerPresentation = {
  name: "PlayStation 5 DualSense",
  statusName: "PS5 DualSense",
  connectedLabel: "PS5 DualSense 已连接",
  waitingName: "PS5 DualSense",
  subtitle: "使用 PS5 DualSense 操作当前窗口，支持触控板输入。",
  controls: [
    { key: "x", label: "□ 方块键", keycap: "□", group: "primary" },
    { key: "a", label: "× 叉键", keycap: "×", group: "primary" },
    { key: "b", label: "○ 圆圈键", keycap: "○", group: "primary" },
    { key: "y", label: "△ 三角键", keycap: "△", group: "primary" },
    { key: "menu", label: "Options", keycap: "Options", group: "primary" },
    { key: "leftShoulder", label: "L1", keycap: "L1", group: "primary" },
    { key: "rightShoulder", label: "R1", keycap: "R1", group: "primary" },
    { key: "leftTrigger", label: "L2", keycap: "L2", group: "primary" },
    { key: "rightTrigger", label: "R2", keycap: "R2", group: "primary" },
    ...commonDirectionalControls,
    { key: "view", label: "Create", keycap: "Create", group: "extra" },
    { key: "leftStickButton", label: "L3", keycap: "L3", group: "extra" },
    { key: "rightStickButton", label: "R3", keycap: "R3", group: "extra" },
    { key: "touchpadX", label: "触控板横向滑动", keycap: "触控 ↔", group: "extra" },
    { key: "touchpadY", label: "触控板纵向滑动", keycap: "触控 ↕", group: "extra" },
    { key: "touchpadButton", label: "触控板按下", keycap: "触控按下", group: "extra" },
  ],
};

const tclRc901a: ControllerPresentation = {
  name: "TCL BT_RC901A_B1",
  statusName: "TCL RC901A",
  connectedLabel: "TCL RC901A 已连接",
  waitingName: "TCL RC901A",
  subtitle: "专用驱动会自动识别 22 个已验证按键；无需逐键学习，连接后即可映射。",
  controls: [
    { key: "remoteOk", label: "确认键", keycap: "OK", group: "primary" },
    { key: "remoteBack", label: "返回键", keycap: "↩", group: "primary" },
    { key: "remoteMic", label: "麦克风键", keycap: "MIC", group: "primary" },
    { key: "remoteHome", label: "主页键", keycap: "HOME", group: "primary" },
    { key: "remoteMenu", label: "菜单键", keycap: "MENU", group: "primary" },
    { key: "remoteUp", label: "方向键上", keycap: "↑", group: "directional" },
    { key: "remoteDown", label: "方向键下", keycap: "↓", group: "directional" },
    { key: "remoteLeft", label: "方向键左", keycap: "←", group: "directional" },
    { key: "remoteRight", label: "方向键右", keycap: "→", group: "directional" },
    { key: "remoteVolumeUp", label: "音量 +", keycap: "VOL+", group: "directional" },
    { key: "remoteVolumeDown", label: "音量 −", keycap: "VOL−", group: "directional" },
    { key: "remotePower", label: "电源键", keycap: "⏻", group: "extra" },
    { key: "remoteMute", label: "静音键", keycap: "MUTE", group: "extra" },
    { key: "remoteInput", label: "输入源键", keycap: "INPUT", group: "extra" },
    { key: "remoteRed", label: "红色键", keycap: "R", group: "extra" },
    { key: "remoteGreen", label: "绿色键", keycap: "G", group: "extra" },
    { key: "remoteBlue", label: "蓝色键", keycap: "B", group: "extra" },
    { key: "remoteSettings", label: "设置键", keycap: "SET", group: "extra" },
    { key: "remoteApp1", label: "bilibili 键", keycap: "bilibili", group: "extra" },
    { key: "remoteApp2", label: "奇异果 TV 键", keycap: "奇异果", group: "extra" },
    { key: "remoteBrightnessUp", label: "亮度 +", keycap: "☀+", group: "extra" },
    { key: "remoteBrightnessDown", label: "亮度 −", keycap: "☀−", group: "extra" },
    { key: "remotePictureMode", label: "图像模式", keycap: "PIC", group: "extra" },
  ],
};

export function getControllerPresentation(
  controllerType: ControllerType = "xbox",
): ControllerPresentation {
  if (controllerType === "playStation5") return playStation5;
  if (controllerType === "tclRc901a") return tclRc901a;
  return xbox;
}
