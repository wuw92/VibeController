import { describe, expect, it, vi } from "vitest";
import { createAppBridge } from "./AppBridge";

describe("AppBridge", () => {
  it("matches application replies to the correct change and removes its temporary listener", async () => {
    const listeners = new Set<(event: MessageEvent) => void>();
    const postMessage = vi.fn();
    const bridge = createAppBridge({ postMessage,
      addEventListener: (_, listener) => { listeners.add(listener); },
      removeEventListener: (_, listener) => { listeners.delete(listener); },
    });
    const pending = bridge.request("updateMapping", { x: "shortcut:Enter" });
    const requestId = postMessage.mock.calls[0][0].requestId;
    const reply = { requestId, succeeded: true, configuration: {}, error: null };
    listeners.forEach((listener) => listener(new MessageEvent("message", { data: {
      version: 1, type: "commandResult", payload: reply,
    } })));
    await expect(pending).resolves.toEqual(reply);
    expect(listeners.size).toBe(0);
  });

  it("publishes runtime state messages received from WebView2", () => {
    const listeners = new Set<(event: MessageEvent) => void>();
    const postMessage = vi.fn();
    const webview = {
      postMessage,
      addEventListener: (_type: "message", listener: (event: MessageEvent) => void) => {
        listeners.add(listener);
      },
      removeEventListener: (_type: "message", listener: (event: MessageEvent) => void) => {
        listeners.delete(listener);
      },
    };
    const bridge = createAppBridge(webview);
    const subscriber = vi.fn();
    const unsubscribe = bridge.subscribe(subscriber);

    const message = {
      version: 1,
      type: "runtimeState" as const,
      payload: {
        connectionState: "connected" as const,
        controllerIndex: 0,
        mappingEnabled: true,
        testMode: false,
        packetNumber: 4,
        controls: { x: 1 },
        lastAction: "X → 切换听写快捷键",
      },
    };
    listeners.forEach((listener) => listener(new MessageEvent("message", { data: message })));

    expect(subscriber).toHaveBeenCalledWith(message);
    unsubscribe();
    expect(listeners).toHaveLength(0);
  });

  it("sends versioned commands to the host", () => {
    const postMessage = vi.fn();
    const bridge = createAppBridge({
      postMessage,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
    });

    bridge.send("setMappingEnabled", { enabled: false });

    expect(postMessage).toHaveBeenCalledWith({
      version: 1,
      type: "setMappingEnabled",
      payload: { enabled: false },
    });
  });

  it("serializes every RC901A learning command with the payload expected by the host", () => {
    const postMessage = vi.fn();
    const bridge = createAppBridge({
      postMessage,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
    });

    bridge.send("startRc901aLearning", {
      control: "remoteMic",
      compatibilityOverride: true,
    });
    bridge.send("confirmRc901aLearning", { sessionId: "session-1" });
    bridge.send("retryRc901aLearning", { sessionId: "session-1" });
    bridge.send("cancelRc901aLearning", { sessionId: "session-1" });
    bridge.send("resetRc901aLearnedBindings", {});

    expect(postMessage.mock.calls.map(([message]) => message)).toEqual([
      {
        version: 1,
        type: "startRc901aLearning",
        payload: { control: "remoteMic", compatibilityOverride: true },
      },
      { version: 1, type: "confirmRc901aLearning", payload: { sessionId: "session-1" } },
      { version: 1, type: "retryRc901aLearning", payload: { sessionId: "session-1" } },
      { version: 1, type: "cancelRc901aLearning", payload: { sessionId: "session-1" } },
      { version: 1, type: "resetRc901aLearnedBindings", payload: {} },
    ]);
  });

  it("delivers shortcutCapture host messages to subscribers", () => {
    const listeners = new Set<(event: MessageEvent) => void>();
    const bridge = createAppBridge({
      postMessage: vi.fn(),
      addEventListener: (_type, listener) => { listeners.add(listener); },
      removeEventListener: (_type, listener) => { listeners.delete(listener); },
    });
    const subscriber = vi.fn();
    const unsubscribe = bridge.subscribe(subscriber);

    const message = {
      version: 1,
      type: "shortcutCapture" as const,
      payload: { status: "captured" as const, shortcut: "Ctrl+Alt+V" },
    };
    listeners.forEach((listener) => listener(new MessageEvent("message", { data: message })));

    expect(subscriber).toHaveBeenCalledWith(message);
    unsubscribe();
  });
});
