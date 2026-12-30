import type { CSSProperties } from "react";

interface XboxControllerProps {
  controls: Record<string, number>;
  onSelectControl?(control: string): void;
}

function pressed(controls: Record<string, number>, control: string) {
  return (controls[control] ?? 0) > 0.5;
}

interface HotspotProps {
  testId: string;
  control: string;
  label: string;
  isPressed: boolean;
  className?: string;
  isActive?: boolean;
  style: CSSProperties;
  onSelect?(control: string): void;
}

function Hotspot({ testId, control, label, isPressed, className = "", isActive, style, onSelect }: HotspotProps) {
  return (
    <span
      className={`photo-hotspot ${className}`}
      data-testid={testId}
      data-pressed={isPressed}
      data-active={isActive ?? isPressed}
      data-interactive={onSelect ? "true" : undefined}
      title={onSelect ? `${label}（点击配置映射）` : undefined}
      aria-label={label}
      style={style}
      onClick={onSelect ? () => onSelect(control) : undefined}
    />
  );
}

export function XboxController({ controls, onSelectControl }: XboxControllerProps) {
  const leftX = Math.round((controls.leftStickX ?? 0) * 12);
  const leftY = Math.round(-(controls.leftStickY ?? 0) * 12);
  const rightX = Math.round((controls.rightStickX ?? 0) * 12);
  const rightY = Math.round(-(controls.rightStickY ?? 0) * 12);

  return (
    <div className="controller-photo-stage" role="img" aria-label="Xbox 手柄实时状态">
      <img
        className="controller-photo"
        data-testid="controller-photo"
        src="/forza-controller-white-v1.png"
        alt=""
        draggable="false"
      />

      <Hotspot testId="control-y" control="y" label="Y 键" isPressed={pressed(controls, "y")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "70.9%", top: "19.2%" }} />
      <Hotspot testId="control-x" control="x" label="X 键" isPressed={pressed(controls, "x")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "65.6%", top: "28.1%" }} />
      <Hotspot testId="control-b" control="b" label="B 键" isPressed={pressed(controls, "b")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "76.5%", top: "28.7%" }} />
      <Hotspot testId="control-a" control="a" label="A 键" isPressed={pressed(controls, "a")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "71%", top: "37.3%" }} />

      <Hotspot
        testId="control-left-stick-button"
        control="leftStickButton"
        label="左摇杆与 L3"
        isPressed={pressed(controls, "leftStickButton")}
        isActive={Math.abs(controls.leftStickX ?? 0) > 0.04 || Math.abs(controls.leftStickY ?? 0) > 0.04 || pressed(controls, "leftStickButton")}
        onSelect={onSelectControl}
        className="photo-hotspot--stick"
        style={{ left: "29.1%", top: "28.4%", transform: `translate(-50%, -50%) translate(${leftX}px, ${leftY}px)` }}
      />
      <Hotspot
        testId="control-right-stick-button"
        control="rightStickButton"
        label="右摇杆与 R3"
        isPressed={pressed(controls, "rightStickButton")}
        isActive={Math.abs(controls.rightStickX ?? 0) > 0.04 || Math.abs(controls.rightStickY ?? 0) > 0.04 || pressed(controls, "rightStickButton")}
        onSelect={onSelectControl}
        className="photo-hotspot--stick"
        style={{ left: "60.5%", top: "48.5%", transform: `translate(-50%, -50%) translate(${rightX}px, ${rightY}px)` }}
      />

      <Hotspot testId="control-dpad-up" control="dPadUp" label="方向键上" isPressed={pressed(controls, "dPadUp")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-vertical" style={{ left: "38.9%", top: "44.2%" }} />
      <Hotspot testId="control-dpad-down" control="dPadDown" label="方向键下" isPressed={pressed(controls, "dPadDown")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-vertical" style={{ left: "38.9%", top: "55.1%" }} />
      <Hotspot testId="control-dpad-left" control="dPadLeft" label="方向键左" isPressed={pressed(controls, "dPadLeft")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-horizontal" style={{ left: "34.8%", top: "49.7%" }} />
      <Hotspot testId="control-dpad-right" control="dPadRight" label="方向键右" isPressed={pressed(controls, "dPadRight")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-horizontal" style={{ left: "43.1%", top: "49.7%" }} />

      <Hotspot testId="control-view" control="view" label="View 键" isPressed={pressed(controls, "view")} onSelect={onSelectControl} className="photo-hotspot--utility" style={{ left: "44.1%", top: "28.5%" }} />
      <Hotspot testId="control-menu" control="menu" label="Menu 键" isPressed={pressed(controls, "menu")} onSelect={onSelectControl} className="photo-hotspot--utility" style={{ left: "55.7%", top: "29.6%" }} />

      <Hotspot testId="control-left-bumper" control="leftShoulder" label="LB" isPressed={pressed(controls, "leftBumper")} onSelect={onSelectControl} className="photo-hotspot--shoulder" style={{ left: "31%", top: "8.5%" }} />
      <Hotspot testId="control-right-bumper" control="rightShoulder" label="RB" isPressed={pressed(controls, "rightBumper")} onSelect={onSelectControl} className="photo-hotspot--shoulder" style={{ left: "69%", top: "8.5%" }} />
      <Hotspot testId="control-left-trigger" control="leftTrigger" label="LT" isPressed={pressed(controls, "leftTrigger")} onSelect={onSelectControl} className="photo-hotspot--trigger" style={{ left: "22%", top: "10.5%" }} />
      <Hotspot testId="control-right-trigger" control="rightTrigger" label="RT" isPressed={pressed(controls, "rightTrigger")} onSelect={onSelectControl} className="photo-hotspot--trigger" style={{ left: "78%", top: "10.5%" }} />
    </div>
  );
}
