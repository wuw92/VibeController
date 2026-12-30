import { act, cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { createAppBridge } from "../app/AppBridge";
import { ShortcutRecorder } from "./ShortcutRecorder";

function createTestBridge() {
  const listeners = new Set<(event: MessageEvent) => void>();
  const postMessage = vi.fn();
  const bridge = createAppBridge({
    postMessage,
    addEventListener: (_type, listener) => { listeners.add(listener); },
    removeEventListener: (_type, listener) => { listeners.delete(listener); },
  });
  const emit = (data: unknown) => {
    listeners.forEach((listener) => listener(new MessageEvent("message", { data })));
  };
  return { bridge, postMessage, emit };
}

afterEach(cleanup);

describe("ShortcutRecorder", () => {
  it("starts and stops native shortcut capture on focus, blur, and unmount", () => {
    const { bridge, postMessage } = createTestBridge();
    const { unmount } = render(<ShortcutRecorder value="" onChange={vi.fn()} bridge={bridge} />);
    const input = screen.getByLabelText("自定义快捷键");

    fireEvent.focus(input);
    expect(postMessage).toHaveBeenLastCalledWith({
      version: 1,
      type: "startShortcutCapture",
      payload: {},
    });

    fireEvent.blur(input);
    expect(postMessage).toHaveBeenLastCalledWith({
      version: 1,
      type: "stopShortcutCapture",
      payload: {},
    });

    fireEvent.focus(input);
    unmount();
    expect(postMessage).toHaveBeenLastCalledWith({
      version: 1,
      type: "stopShortcutCapture",
      payload: {},
    });
  });

  it("applies host-captured shortcuts and exits recording without redundant stop", () => {
    const { bridge, postMessage, emit } = createTestBridge();
    const onChange = vi.fn();
    render(<ShortcutRecorder value="" onChange={onChange} bridge={bridge} />);
    const input = screen.getByLabelText("自定义快捷键");

    act(() => {
      input.focus();
    });
    postMessage.mockClear();

    act(() => {
      emit({
        version: 1,
        type: "shortcutCapture",
        payload: { status: "preview", shortcut: "Ctrl + Shift + ..." },
      });
    });
    expect(input).toHaveValue("Ctrl + Shift + ...");

    act(() => {
      emit({
        version: 1,
        type: "shortcutCapture",
        payload: { status: "captured", shortcut: "Ctrl+Shift+Space" },
      });
    });

    expect(onChange).toHaveBeenCalledWith("Ctrl+Shift+Space");
    expect(document.activeElement).not.toBe(input);
    expect(postMessage).not.toHaveBeenCalled();
  });

  it("cancels recording on host cancel or bare Escape without calling onChange", () => {
    const { bridge, emit } = createTestBridge();
    const onChange = vi.fn();
    render(<ShortcutRecorder value="Ctrl+K" onChange={onChange} bridge={bridge} />);
    const input = screen.getByLabelText("自定义快捷键");

    act(() => {
      input.focus();
    });
    act(() => {
      emit({
        version: 1,
        type: "shortcutCapture",
        payload: { status: "cancelled", shortcut: null },
      });
    });
    expect(onChange).not.toHaveBeenCalled();
    expect(document.activeElement).not.toBe(input);

    act(() => {
      input.focus();
    });
    fireEvent.keyDown(input, { key: "Escape" });
    expect(onChange).not.toHaveBeenCalled();
    expect(document.activeElement).not.toBe(input);
  });
});
