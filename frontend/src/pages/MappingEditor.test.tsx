import { cleanup, fireEvent, render, screen, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { RuntimeConfiguration } from "../app/types";
import { MappingEditor } from "./MappingEditor";

afterEach(cleanup);
const configuration: RuntimeConfiguration = {
  controllerType: "xbox", activeControllerIndex: 0, mouseSpeed: 50, scrollSpeed: 50, deadZone: .12,
  startWithWindows: false, mappings: { x: "shortcut:F12", a: "shortcut:Enter", leftStickX: "mouseMove" },
  overrides: { editor: { x: "none" } },
};
const choose = (label: string, value: string) => fireEvent.change(screen.getByLabelText(label), { target: { value } });

describe("MappingEditor", () => {
  it("edits only the selected key and distinguishes an explicit none from inheritance", () => {
    const onSave = vi.fn(), onReset = vi.fn();
    render(<MappingEditor configuration={configuration} onSave={onSave} onReset={onReset} />);
    expect(screen.getByLabelText("自定义快捷键")).toHaveValue("F12");
    choose("适用范围", "editor");
    expect(screen.getByLabelText("绑定操作")).toHaveValue("none");
    fireEvent.click(screen.getByText("恢复全局"));
    expect(onReset).toHaveBeenCalledWith("editor", "x");
    fireEvent.click(screen.getByRole("button", { name: "A 按键" }));
    expect(screen.getByLabelText("自定义快捷键")).toHaveValue("Enter");
    expect(screen.getByText("恢复全局")).toBeDisabled();
    fireEvent.keyDown(screen.getByLabelText("自定义快捷键"), { key: "k", ctrlKey: true });
    expect(onSave).toHaveBeenCalledWith("editor", { a: "shortcut:Ctrl+K" });
    fireEvent.click(screen.getByText("清除应用覆盖"));
    expect(onReset).toHaveBeenCalledWith("editor");
  });

  it("creates a process scope only on first binding and validates window targets", () => {
    const onSave = vi.fn();
    render(<MappingEditor configuration={configuration} onSave={onSave} onReset={vi.fn()} />);
    fireEvent.click(screen.getByText("添加应用"));
    choose("应用进程名", "Notepad.EXE");
    fireEvent.click(screen.getByText("选择"));
    choose("绑定操作", "activate");
    choose("目标进程", "C:/app.exe");
    expect(screen.getByText("应用")).toBeDisabled();
    expect(onSave).not.toHaveBeenCalled();
    choose("目标进程", "Some App.exe");
    fireEvent.click(screen.getByText("应用"));
    expect(onSave).toHaveBeenCalledWith("notepad", { x: "activate:some app" });
  });

  it("waits for the host and limits axes to movement and scrolling", () => {
    const props = { onSave: vi.fn(), onReset: vi.fn() };
    const { rerender } = render(<MappingEditor {...props} />);
    expect(screen.getByLabelText("绑定操作")).toBeDisabled();
    rerender(<MappingEditor {...props} configuration={configuration} />);
    fireEvent.click(screen.getByRole("button", { name: "左摇杆横轴" }));
    expect(within(screen.getByLabelText("绑定操作")).getAllByRole("option").map((item) => item.getAttribute("value")))
      .toEqual(["mouseMove", "mouseScroll", "none"]);
  });

  it("uses PlayStation symbols, shoulder names and touchpad controls for PS5", () => {
    const onSave = vi.fn();
    render(
      <MappingEditor
        configuration={{ ...configuration, controllerType: "playStation5" }}
        onSave={onSave}
        onReset={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", { name: "□ 方块键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "× 叉键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "○ 圆圈键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "△ 三角键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "L1" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "R1" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "L2" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "R2" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "触控板横向滑动" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "触控板纵向滑动" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "触控板按下" })).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "触控板按下" }));
    choose("绑定操作", "mouseRightClick");
    expect(onSave).toHaveBeenCalledWith("", { touchpadButton: "mouseRightClick" });
  });

  it("uses neutral remote controls and RC901A defaults for TCL", () => {
    const onSave = vi.fn();
    render(
      <MappingEditor
        configuration={{ ...configuration, controllerType: "tclRc901a" }}
        onSave={onSave}
        onReset={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", { name: "确认键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "返回键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "主页键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "麦克风键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "音量 +" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "电源键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "输入源键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "红色键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "绿色键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "蓝色键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "设置键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "bilibili 键" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "奇异果 TV 键" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "爱奇艺键" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "频道 +" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "数字键 0" })).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "麦克风键" }));
    choose("绑定操作", "keyboardShortcut");
    expect(onSave).not.toHaveBeenCalled();
    fireEvent.keyDown(screen.getByLabelText("自定义快捷键"), { key: "F9" });
    expect(onSave).toHaveBeenCalledWith("", { remoteMic: "shortcut:F9" });
  });

  it("auto-selects a control when pressed on the controller and flags duplicate bindings", () => {
    const onRefreshProcesses = vi.fn();
    const duplicateConfig: RuntimeConfiguration = {
      ...configuration,
      runningProcesses: ["chatgpt", "code"],
      mappings: { x: "shortcut:Ctrl+K", a: "shortcut:Ctrl+K", b: "shortcut:Backspace" },
    };
    const { rerender } = render(
      <MappingEditor
        configuration={duplicateConfig}
        controls={{ b: 0 }}
        onSave={vi.fn()}
        onReset={vi.fn()}
        onRefreshProcesses={onRefreshProcesses}
      />,
    );

    expect(screen.getByText("重复绑定：A 按键 也会触发该操作。")).toBeInTheDocument();

    rerender(
      <MappingEditor
        configuration={duplicateConfig}
        controls={{ b: 1 }}
        onSave={vi.fn()}
        onReset={vi.fn()}
        onRefreshProcesses={onRefreshProcesses}
      />,
    );
    expect(screen.getByRole("heading", { level: 2 })).toHaveTextContent("B 按键");

    fireEvent.click(screen.getByText("添加应用"));
    expect(onRefreshProcesses).toHaveBeenCalledOnce();
    expect(document.querySelectorAll("#running-processes-list option")).toHaveLength(3);
  });
});
