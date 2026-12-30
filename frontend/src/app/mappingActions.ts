export const actionOptions = [
  ["keyboardShortcut", "键盘快捷键"],
  ["mouseMove", "鼠标：移动"],
  ["mouseLeftClick", "鼠标：左键单击"],
  ["mouseRightClick", "鼠标：右键单击"],
  ["mouseScroll", "鼠标：随轴方向滚动"],
  ["mouseScrollUp", "鼠标：滚轮向上"],
  ["mouseScrollDown", "鼠标：滚轮向下"],
  ["activate", "激活窗口"],
  ["none", "不执行操作"],
] as const;

const labels = new Map<string, string>(actionOptions);
export const axes = new Set(["leftStickX", "leftStickY", "rightStickX", "rightStickY", "touchpadX", "touchpadY"]);

export function mappingLabel(action = "none") {
  if (action.startsWith("shortcut:")) return `键盘：${action.slice(9)}`;
  if (action.startsWith("activate:")) return `激活窗口：${action.slice(9)}`;
  return labels.get(action) ?? "未设置";
}
