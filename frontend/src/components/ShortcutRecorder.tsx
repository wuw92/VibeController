import { useCallback, useEffect, useRef, useState } from "react";
import { appBridge, type AppBridge } from "../app/AppBridge";

interface ShortcutRecorderProps {
  value: string;
  onChange(value: string): void;
  onRecordingChange?(recording: boolean): void;
  bridge?: AppBridge;
}

export function ShortcutRecorder({ value, onChange, onRecordingChange, bridge = appBridge }: ShortcutRecorderProps) {
  const [isRecording, setIsRecording] = useState(false);
  const [preview, setPreview] = useState("");
  const capturingRef = useRef(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const onChangeRef = useRef(onChange);
  const onRecordingChangeRef = useRef(onRecordingChange);
  onChangeRef.current = onChange;
  onRecordingChangeRef.current = onRecordingChange;

  const stopCapture = useCallback((notifyHost = true) => {
    if (!capturingRef.current) return;
    capturingRef.current = false;
    setIsRecording(false);
    setPreview("");
    onRecordingChangeRef.current?.(false);
    if (notifyHost) {
      bridge.send("stopShortcutCapture", {});
    }
  }, [bridge]);

  const startCapture = useCallback(() => {
    if (capturingRef.current) return;
    capturingRef.current = true;
    setIsRecording(true);
    setPreview("");
    onRecordingChangeRef.current?.(true);
    bridge.send("startShortcutCapture", {});
  }, [bridge]);

  useEffect(() => {
    if (!isRecording) return;
    const unsubscribe = bridge.subscribe((message) => {
      if (message.type !== "shortcutCapture") return;
      const { status, shortcut } = message.payload;
      if (status === "preview") {
        setPreview(shortcut ?? "");
        return;
      }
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

  const formatDomModifiers = (event: React.KeyboardEvent<HTMLInputElement>) => {
    const parts = [
      (event.ctrlKey || event.key === "Control") && "Ctrl",
      (event.shiftKey || event.key === "Shift") && "Shift",
      (event.altKey || event.key === "Alt") && "Alt",
      (event.metaKey || event.key === "Meta") && "Win",
    ].filter(Boolean);
    return parts.length > 0 ? `${parts.join(" + ")} + ...` : "";
  };

  const record = (event: React.KeyboardEvent<HTMLInputElement>) => {
    event.preventDefault();
    if (event.key === "Escape" && !event.ctrlKey && !event.shiftKey && !event.altKey && !event.metaKey) {
      stopCapture(true);
      inputRef.current?.blur();
      return;
    }
    if (event.nativeEvent.isComposing || ["Control", "Shift", "Alt", "Meta", "Dead", "Process"].includes(event.key)) {
      if (["Control", "Shift", "Alt", "Meta"].includes(event.key)) {
        setPreview(formatDomModifiers(event));
      }
      return;
    }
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

  const handleKeyUp = (event: React.KeyboardEvent<HTMLInputElement>) => {
    if (!isRecording) return;
    if (["Control", "Shift", "Alt", "Meta"].includes(event.key)) {
      const parts = [
        event.ctrlKey && event.key !== "Control" && "Ctrl",
        event.shiftKey && event.key !== "Shift" && "Shift",
        event.altKey && event.key !== "Alt" && "Alt",
        event.metaKey && event.key !== "Meta" && "Win",
      ].filter(Boolean);
      setPreview(parts.length > 0 ? `${parts.join(" + ")} + ...` : "");
    }
  };

  const displayValue = isRecording && preview ? preview : value;

  return (
    <label className="field-stack">
      <span>快捷键</span>
      <input
        ref={inputRef}
        className="shortcut-recorder-input"
        aria-label="自定义快捷键"
        data-recording={isRecording || undefined}
        value={displayValue}
        placeholder={isRecording ? "请按下组合键（Esc 取消）" : "点击这里，然后按下组合键"}
        readOnly
        onFocus={startCapture}
        onBlur={() => stopCapture(true)}
        onKeyDown={record}
        onKeyUp={handleKeyUp}
      />
      <small>{isRecording ? "正在录制快捷键，按 Esc 取消。" : "点击输入框后按下组合键，修改即生效。"}</small>
    </label>
  );
}
