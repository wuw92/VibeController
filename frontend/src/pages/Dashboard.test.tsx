import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { Dashboard } from "./Dashboard";
import type { RuntimeStatePayload } from "../app/types";
import globalStyles from "../styles/global.css?raw";

const connectedState: RuntimeStatePayload = {
  connectionState: "connected",
  controllerIndex: 0,
  mappingEnabled: true,
  testMode: false,
  packetNumber: 12,
  controls: { x: 1, a: 0, leftStickX: 0.25, leftTrigger: 1, leftStickButton: 1 },
  lastAction: "X → 切换听写快捷键",
};

const photographedRemoteControls = [
  "power",
  "mute",
  "input",
  "red",
  "green",
  "blue",
  "up",
  "left",
  "ok",
  "right",
  "down",
  "back",
  "volume-up",
  "home",
  "menu",
  "volume-down",
  "settings",
  "app1",
  "app2",
  "mic",
] as const;

describe("Dashboard", () => {
  it("shows controller input on the left and its operation on the right", () => {
    const configuration = { controllerType: "xbox" as const, activeControllerIndex: 0,
      mouseSpeed: 50, scrollSpeed: 50, deadZone: .12, startWithWindows: false,
      mappings: { a: "shortcut:Enter" } };
    const { container } = render(<Dashboard state={{ ...connectedState, configuration }} onToggleMapping={() => {}} />);
    const row = container.querySelector(".control-row")!;
    expect(row.children[0]).toHaveClass("keycap");
    expect(row.children[0]).toHaveTextContent("A");
    expect(row.children[1]).toHaveTextContent("键盘：Enter");
  });

  it("shows inherited keys and explicit overrides for the active process", () => {
    const configuration = { controllerType: "xbox" as const, activeControllerIndex: 0,
      mouseSpeed: 50, scrollSpeed: 50, deadZone: .12, startWithWindows: false,
      mappings: { x: "shortcut:F12", a: "shortcut:Enter", b: "shortcut:Backspace" },
      activeApp: "editor", overrides: { editor: { x: "none", a: "shortcut:F8" } } };
    render(<Dashboard state={{ ...connectedState, configuration }} onToggleMapping={vi.fn()} />);
    expect(screen.getByText("键盘：F8")).toBeInTheDocument();
    expect(screen.getByText("键盘：Backspace")).toBeInTheDocument();
    expect(screen.queryByText("键盘：F12")).not.toBeInTheDocument();
  });

  it("allows global execution unless testing", () => {
    const configuration = { controllerType: "xbox" as const, activeControllerIndex: 0,
      mouseSpeed: 50, scrollSpeed: 50, deadZone: .12, startWithWindows: false,
      mappings: {}, activeApp: null };
    const { rerender } = render(<Dashboard state={{ ...connectedState, configuration }} onToggleMapping={() => {}} />);
    expect(screen.getByText("映射可执行")).toBeInTheDocument();
    rerender(<Dashboard state={{ ...connectedState, configuration, testMode: true }} onToggleMapping={() => {}} />);
    expect(screen.getByText("测试中：仅检测输入")).toBeInTheDocument();
    expect(screen.queryByText("映射可执行")).not.toBeInTheDocument();
  });

  it("shows connected runtime state and immediate controller feedback", () => {
    render(<Dashboard state={connectedState} onToggleMapping={vi.fn()} />);

    expect(screen.getByRole("heading", { name: "设备状态" })).toBeInTheDocument();
    expect(screen.getByText("Xbox 手柄已连接")).toBeInTheDocument();
    expect(screen.getByText("等待配置")).toBeInTheDocument();
    expect(screen.getByText("X → 切换听写快捷键")).toBeInTheDocument();
    expect(screen.getByTestId("controller-photo")).toHaveAttribute(
      "src",
      expect.stringContaining("forza-controller-white-v1.png"),
    );
    expect(screen.getByTestId("control-x")).toHaveAttribute("data-pressed", "true");
    expect(screen.getByTestId("control-left-trigger")).toHaveAttribute("data-pressed", "true");
    expect(screen.getByTestId("control-left-stick-button")).toHaveAttribute("data-pressed", "true");
    expect(screen.getByTestId("control-left-stick-button")).toHaveStyle({
      transform: "translate(-50%, -50%) translate(3px, 0px)",
    });
  });

  it("shows the DualSense artwork, symbols and touchpad feedback for PS5", () => {
    render(
      <Dashboard
        state={{
          ...connectedState,
          controls: { x: 1, touchpadButton: 1, touchpadX: 0.4, touchpadY: -0.2 },
          configuration: {
            controllerType: "playStation5",
            activeControllerIndex: 0,
            mouseSpeed: 50,
            scrollSpeed: 50,
            deadZone: 0.12,
            startWithWindows: false,
            mappings: { touchpadX: "mouseMove" },
          },
        }}
        onToggleMapping={vi.fn()}
      />,
    );

    expect(screen.getByText("PS5 DualSense 已连接")).toBeInTheDocument();
    expect(screen.getByTestId("controller-photo")).toHaveAttribute(
      "src",
      expect.stringContaining("dualsense-black.png"),
    );
    expect(screen.getByTestId("control-square")).toHaveAttribute("data-pressed", "true");
    expect(screen.getByTestId("control-touchpad")).toHaveAttribute("data-pressed", "true");
    expect(screen.getByText("鼠标：移动")).toBeInTheDocument();
  });

  it("shows the real TCL remote with verified Windows HID feedback", () => {
    const { container } = render(
      <Dashboard
        state={{
          ...connectedState,
          controls: {
            remoteUp: 1,
            remoteDown: 0,
            remoteLeft: 0,
            remoteRight: 0,
            remoteOk: 1,
            remoteMic: 0,
            remoteBrightnessUp: 1,
            remoteBrightnessDown: 0,
            remotePictureMode: 0,
          },
          configuration: {
            controllerType: "tclRc901a",
            activeControllerIndex: 0,
            mouseSpeed: 50,
            scrollSpeed: 50,
            deadZone: 0.12,
            startWithWindows: false,
            mappings: {},
          },
        }}
        onToggleMapping={vi.fn()}
      />,
    );

    expect(screen.getByText("TCL RC901A 已连接")).toBeInTheDocument();
    expect(screen.getByTestId("tcl-remote-visual")).toBeInTheDocument();
    expect(screen.getByTestId("controller-photo")).toHaveAttribute(
      "src",
      expect.stringContaining("tcl-rc901a.jpg"),
    );
    expect(screen.getByTestId("control-remote-up")).toHaveAttribute("data-pressed", "true");
    expect(screen.getByTestId("control-remote-down")).toHaveAttribute("data-pressed", "false");
    expect(screen.getByTestId("control-remote-left")).toHaveAttribute("data-pressed", "false");
    expect(screen.getByTestId("control-remote-right")).toHaveAttribute("data-pressed", "false");
    expect(screen.getByTestId("control-remote-ok")).toHaveAttribute("data-pressed", "true");
    expect(container.querySelectorAll('[data-verified="true"]')).toHaveLength(22);
    for (const control of photographedRemoteControls) {
      expect(screen.getByTestId(`control-remote-${control}`)).toBeInTheDocument();
    }
    expect(screen.getByTestId("control-remote-brightness-up")).toHaveAttribute(
      "data-pressed",
      "true",
    );
    expect(screen.getByTestId("control-remote-brightness-down")).toHaveAttribute(
      "data-pressed",
      "false",
    );
    expect(screen.getByTestId("control-remote-picture-mode")).toBeInTheDocument();
    expect(screen.getByRole("group", { name: "遥控器侧边按键" })).toBeInTheDocument();
    expect(screen.getByText(
      "全局",
    )).toBeInTheDocument();
    expect(screen.getByText("Windows HID")).toBeInTheDocument();
    expect(screen.getByText("22 键自动就绪")).toBeInTheDocument();
    expect(screen.queryByText("直接 BLE 模式")).not.toBeInTheDocument();
  });

  it("dims the complete TCL remote workspace when disconnected", () => {
    const { container } = render(
      <Dashboard
        state={{
          ...connectedState,
          connectionState: "disconnected",
          configuration: {
            controllerType: "tclRc901a",
            activeControllerIndex: 0,
            mouseSpeed: 50,
            scrollSpeed: 50,
            deadZone: 0.12,
            startWithWindows: false,
            mappings: {},
          },
        }}
        onToggleMapping={vi.fn()}
      />,
    );

    const disconnectedCard = container.querySelector('.controller-card[data-disconnected="true"]');
    expect(disconnectedCard).toContainElement(screen.getByTestId("tcl-remote-visual"));
    expect(globalStyles.replace(/\r\n/g, "\n")).toContain(
      '.controller-card[data-disconnected="true"] .controller-photo-stage,\n.controller-card[data-disconnected="true"] .tcl-remote-stage {',
    );
  });

  it("pauses mapping from the primary control", () => {
    const onToggleMapping = vi.fn();
    render(<Dashboard state={connectedState} onToggleMapping={onToggleMapping} />);

    fireEvent.click(screen.getByRole("button", { name: "暂停映射" }));

    expect(onToggleMapping).toHaveBeenCalledWith(false);
  });

  it("shows a clear recovery message when the controller is disconnected", () => {
    render(
      <Dashboard
        state={{ ...connectedState, connectionState: "disconnected" }}
        onToggleMapping={vi.fn()}
      />,
    );

    expect(screen.getByText("等待 Xbox 手柄")).toBeInTheDocument();
    expect(screen.getByText("连接后会自动恢复，无需重新配置")).toBeInTheDocument();
  });

  it("can enter input test mode without dispatching actions", () => {
    const onToggleTestMode = vi.fn();
    render(<Dashboard state={connectedState} onToggleMapping={vi.fn()} onToggleTestMode={onToggleTestMode} />);
    fireEvent.click(screen.getByRole("button", { name: "测试输入" }));
    expect(onToggleTestMode).toHaveBeenCalledWith(true);
  });

  it("does not invent shortcut mappings before configuration arrives", () => {
    render(<Dashboard state={connectedState} onToggleMapping={vi.fn()} />);

    expect(screen.getByText("等待主机配置")).toBeInTheDocument();
    expect(screen.queryByText("删除上一个字符（Backspace）")).not.toBeInTheDocument();
  });

  it("jumps to the clicked hotspot control on the controller graphic", () => {
    const onSelectControl = vi.fn();
    render(<Dashboard state={connectedState} onToggleMapping={vi.fn()} onSelectControl={onSelectControl} />);
    fireEvent.click(screen.getByTestId("control-left-bumper"));
    expect(onSelectControl).toHaveBeenCalledWith("leftShoulder");
  });
});
