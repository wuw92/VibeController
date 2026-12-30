import type { CSSProperties } from "react";

interface PlayStationControllerProps {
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

export function PlayStationController({ controls, onSelectControl }: PlayStationControllerProps) {
  const leftX = Math.round((controls.leftStickX ?? 0) * 10);
  const leftY = Math.round(-(controls.leftStickY ?? 0) * 10);
  const rightX = Math.round((controls.rightStickX ?? 0) * 10);
  const rightY = Math.round(-(controls.rightStickY ?? 0) * 10);
  const touchX = controls.touchpadX ?? 0;
  const touchY = controls.touchpadY ?? 0;
  const touchPressed = pressed(controls, "touchpadButton");
  const touchActive = touchPressed || Math.abs(touchX) > 0.001 || Math.abs(touchY) > 0.001;

  return (
    <div className="controller-photo-stage controller-photo-stage--dualsense" role="img" aria-label="PS5 DualSense 实时状态">
      <img
        className="controller-photo"
        data-testid="controller-photo"
        src="/dualsense-black.png"
        alt=""
        draggable="false"
      />

      <Hotspot testId="control-triangle" control="y" label="三角键" isPressed={pressed(controls, "y")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "81.4%", top: "32.5%" }} />
      <Hotspot testId="control-square" control="x" label="方块键" isPressed={pressed(controls, "x")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "74.6%", top: "39.2%" }} />
      <Hotspot testId="control-circle" control="b" label="圆圈键" isPressed={pressed(controls, "b")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "88.3%", top: "39.2%" }} />
      <Hotspot testId="control-cross" control="a" label="叉键" isPressed={pressed(controls, "a")} onSelect={onSelectControl} className="photo-hotspot--face" style={{ left: "81.4%", top: "46.1%" }} />

      <Hotspot
        testId="control-left-stick-button"
        control="leftStickButton"
        label="左摇杆与 L3"
        isPressed={pressed(controls, "leftStickButton")}
        isActive={Math.abs(controls.leftStickX ?? 0) > 0.04 || Math.abs(controls.leftStickY ?? 0) > 0.04 || pressed(controls, "leftStickButton")}
        onSelect={onSelectControl}
        className="photo-hotspot--stick"
        style={{ left: "36.9%", top: "52.5%", transform: `translate(-50%, -50%) translate(${leftX}px, ${leftY}px)` }}
      />
      <Hotspot
        testId="control-right-stick-button"
        control="rightStickButton"
        label="右摇杆与 R3"
        isPressed={pressed(controls, "rightStickButton")}
        isActive={Math.abs(controls.rightStickX ?? 0) > 0.04 || Math.abs(controls.rightStickY ?? 0) > 0.04 || pressed(controls, "rightStickButton")}
        onSelect={onSelectControl}
        className="photo-hotspot--stick"
        style={{ left: "66.8%", top: "52.5%", transform: `translate(-50%, -50%) translate(${rightX}px, ${rightY}px)` }}
      />

      <Hotspot testId="control-dpad-up" control="dPadUp" label="方向键上" isPressed={pressed(controls, "dPadUp")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-vertical" style={{ left: "22.9%", top: "34.0%" }} />
      <Hotspot testId="control-dpad-down" control="dPadDown" label="方向键下" isPressed={pressed(controls, "dPadDown")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-vertical" style={{ left: "22.9%", top: "45.1%" }} />
      <Hotspot testId="control-dpad-left" control="dPadLeft" label="方向键左" isPressed={pressed(controls, "dPadLeft")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-horizontal" style={{ left: "17.4%", top: "39.5%" }} />
      <Hotspot testId="control-dpad-right" control="dPadRight" label="方向键右" isPressed={pressed(controls, "dPadRight")} onSelect={onSelectControl} className="photo-hotspot--dpad photo-hotspot--dpad-horizontal" style={{ left: "28.2%", top: "39.5%" }} />

      <Hotspot testId="control-create" control="view" label="Create 键" isPressed={pressed(controls, "view")} onSelect={onSelectControl} className="photo-hotspot--utility" style={{ left: "30.3%", top: "29.0%" }} />
      <Hotspot testId="control-options" control="menu" label="Options 键" isPressed={pressed(controls, "menu")} onSelect={onSelectControl} className="photo-hotspot--utility" style={{ left: "74.1%", top: "29.0%" }} />

      <Hotspot testId="control-left-bumper" control="leftShoulder" label="L1" isPressed={pressed(controls, "leftBumper")} onSelect={onSelectControl} className="photo-hotspot--shoulder" style={{ left: "23.2%", top: "22.8%" }} />
      <Hotspot testId="control-right-bumper" control="rightShoulder" label="R1" isPressed={pressed(controls, "rightBumper")} onSelect={onSelectControl} className="photo-hotspot--shoulder" style={{ left: "79.4%", top: "22.8%" }} />
      <Hotspot testId="control-left-trigger" control="leftTrigger" label="L2" isPressed={pressed(controls, "leftTrigger")} onSelect={onSelectControl} className="photo-hotspot--trigger" style={{ left: "23.2%", top: "20.1%" }} />
      <Hotspot testId="control-right-trigger" control="rightTrigger" label="R2" isPressed={pressed(controls, "rightTrigger")} onSelect={onSelectControl} className="photo-hotspot--trigger" style={{ left: "79.4%", top: "20.1%" }} />

      <Hotspot
        testId="control-touchpad"
        control="touchpadButton"
        label="触控板滑动与按下"
        isPressed={touchPressed}
        isActive={touchActive}
        onSelect={onSelectControl}
        className="photo-hotspot--touchpad"
        style={{ left: "52.6%", top: "32.2%" }}
      />
    </div>
  );
}
