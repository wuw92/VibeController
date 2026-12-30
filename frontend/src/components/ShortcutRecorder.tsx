import { useCallback, useEffect, useRef, useState } from "react";
import { appBridge, type AppBridge } from "../app/AppBridge";

interface ShortcutRecorderProps {
  value: string;
  onChange(value: string): void;
  bridge?: AppBridge;
}

export function ShortcutRecorder({ value, onChange, bridge = appBridge }: ShortcutRecorderProps) {
  const [isRecording, setIsRecording] = useState(false);
  const capturingRef = useRef(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const onChangeRef = useRef(onChange);
  onChangeRef.current = onChange;

  const stopCapture = useCallback((notifyHost = true) => {
    if (!capturingRef.current) return;
    capturingRef.current = false;
    setIsRecording(false);
    if (notifyHost) {
      bridge.send("stopShortcutCapture", {});
    }
  }, [bridge]);

  const startCapture = useCallback(() => {
    if (capturingRef.current) return;
    capturingRef.current = true;
    setIsRecording(true);
    bridge.send("startShortcutCapture", {});
  }, [bridge]);

  useEffect(() => {
    if (!isRecording) return;
    const unsubscribe = bridge.subscribe((message) => {
      if (message.type !== "shortcutCapture") return;
      const { status, shortcut } = message.payload;
      // Host hook has already unhooked on capture/cancel; clear local state without redundant stop.
      stopCapture(false);
      if (status === "captured" && shortcut) {
        onChangeRef.current(shortcut);
      }
      inputRef.current?.blur();
    });
    const handleWindowBlur = () => {
      stopCapture(true);
      inputRef.current?.blur();
    };
    window.addEventListener("blur", handleWindowBlur);
    return () => {
      unsubscribe();
      window.removeEventListener("blur", handleWindowBlur);
    };
  }, [bridge, isRecording, stopCapture]);

  useEffect(() => () => {
    stopCapture(true);
  }, [stopCapture]);

  const record = (event: React.KeyboardEvent<HTMLInputElement>) => {
    event.preventDefault();
    if (event.key === "Escape" && !event.ctrlKey && !event.shiftKey && !event.altKey && !event.metaKey) {
      stopCapture(true);
      inputRef.current?.blur();
      return;
    }
    if (event.nativeEvent.isComposing || ["Control", "Shift", "Alt", "Meta", "Dead", "Process"].includes(event.key)) return;
    const parts = [
      event.ctrlKey && "Ctrl",
      event.shiftKey && "Shift",
      event.altKey && "Alt",
      event.metaKey && "Win",
      event.key === " " ? "Space" : event.key === "+" ? "Plus" : event.key.length === 1 ? event.key.toUpperCase() : event.key,
    ].filter(Boolean);
    stopCapture(true);
    onChange(parts.join("+"));
    inputRef.current?.blur();
  };

  return (
    <label className="field-stack">
      <span>快捷键</span>
      <input
        ref={inputRef}
        aria-label="自定义快捷键"
        data-recording={isRecording || undefined}
        value={value}
        placeholder={isRecording ? "请按下组合键（Esc 取消）" : "点击这里，然后按下组合键"}
        readOnly
        onFocus={startCapture}
        onBlur={() => stopCapture(true)}
        onKeyDown={record}
      />
      <small>{isRecording ? "正在录制快捷键，按 Esc 取消。" : "点击输入框后按下组合键，修改即生效。"}</small>
    </label>
  );
}
