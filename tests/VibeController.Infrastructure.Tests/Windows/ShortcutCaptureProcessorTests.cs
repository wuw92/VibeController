using System.Text.Json;
using VibeController.App.Services;
using VibeController.Core.Mapping;
using VibeController.Infrastructure.Settings;
using VibeController.Infrastructure.Windows;

namespace VibeController.Infrastructure.Tests.Windows;

public sealed class ShortcutCaptureProcessorTests
{
    [Fact]
    public void Process_SwallowsModifiersAndCapturesCanonicalCombination()
    {
        var processor = new ShortcutCaptureProcessor();

        var ctrlDown = processor.Process(0xA2, isKeyDown: true, isInjected: false);
        Assert.True(ctrlDown.Swallow);
        Assert.Null(ctrlDown.CapturedShortcut);
        Assert.Equal("Ctrl + ...", ctrlDown.Preview);
        Assert.False(ctrlDown.Cancelled);

        var shiftDown = processor.Process(0xA0, isKeyDown: true, isInjected: false);
        Assert.True(shiftDown.Swallow);
        Assert.Null(shiftDown.CapturedShortcut);
        Assert.Equal("Ctrl + Shift + ...", shiftDown.Preview);

        var spaceDown = processor.Process(0x20, isKeyDown: true, isInjected: false);
        Assert.True(spaceDown.Swallow);
        Assert.Equal("Ctrl+Shift+Space", spaceDown.CapturedShortcut);
        Assert.False(spaceDown.Cancelled);

        Assert.True(MappedActionCodec.TryParse($"shortcut:{spaceDown.CapturedShortcut}", out var action));
        Assert.NotEmpty(KeyboardInputBuilder.Build(action.Shortcut!));
    }

    [Fact]
    public void Process_TracksLeftAndRightModifiersIndependently()
    {
        var processor = new ShortcutCaptureProcessor();

        processor.Process(0xA2, isKeyDown: true, isInjected: false); // LControl
        processor.Process(0xA3, isKeyDown: true, isInjected: false); // RControl
        processor.Process(0xA2, isKeyDown: false, isInjected: false); // release LControl

        var keyDown = processor.Process(0x4B, isKeyDown: true, isInjected: false); // K
        Assert.Equal("Ctrl+K", keyDown.CapturedShortcut);
    }

    [Fact]
    public void Process_CancelsOnBareEscape_AndCapturesModifiedEscape()
    {
        var processor = new ShortcutCaptureProcessor();

        var cancel = processor.Process(0x1B, isKeyDown: true, isInjected: false);
        Assert.True(cancel.Swallow);
        Assert.True(cancel.Cancelled);
        Assert.Null(cancel.CapturedShortcut);

        processor.Process(0xA2, isKeyDown: true, isInjected: false);
        var modified = processor.Process(0x1B, isKeyDown: true, isInjected: false);
        Assert.True(modified.Swallow);
        Assert.False(modified.Cancelled);
        Assert.Equal("Ctrl+Escape", modified.CapturedShortcut);
    }

    [Fact]
    public void Process_IgnoresInjectedEvents_AndSwallowsUnsupportedKeysWithoutCompleting()
    {
        var processor = new ShortcutCaptureProcessor();

        var injected = processor.Process(0x41, isKeyDown: true, isInjected: true);
        Assert.False(injected.Swallow);
        Assert.Null(injected.CapturedShortcut);

        var capsLock = processor.Process(0x14, isKeyDown: true, isInjected: false);
        Assert.True(capsLock.Swallow);
        Assert.Null(capsLock.CapturedShortcut);
        Assert.False(capsLock.Cancelled);
    }

    [Fact]
    public async Task ControllerRuntimeService_RoutesShortcutCaptureLifecycleAndEvents()
    {
        var hook = new FakeShortcutCaptureHook();
        var store = new InMemorySettingsStore();
        var messages = new List<string>();
        await using var service = new ControllerRuntimeService(store, shortcutCaptureHook: hook);
        service.StateJsonReady += messages.Add;

        await service.HandleCommandAsync("""{"version":1,"type":"startShortcutCapture","payload":{}}""");
        Assert.Equal(1, hook.StartCount);
        Assert.True(hook.IsCapturing);

        hook.EmitPreview("Ctrl + Shift + ...");
        using (var doc = JsonDocument.Parse(messages.Last()))
        {
            Assert.Equal("shortcutCapture", doc.RootElement.GetProperty("type").GetString());
            var payload = doc.RootElement.GetProperty("payload");
            Assert.Equal("preview", payload.GetProperty("status").GetString());
            Assert.Equal("Ctrl + Shift + ...", payload.GetProperty("shortcut").GetString());
        }

        hook.EmitCaptured("Alt+F12");
        using (var doc = JsonDocument.Parse(messages.Last()))
        {
            Assert.Equal("shortcutCapture", doc.RootElement.GetProperty("type").GetString());
            var payload = doc.RootElement.GetProperty("payload");
            Assert.Equal("captured", payload.GetProperty("status").GetString());
            Assert.Equal("Alt+F12", payload.GetProperty("shortcut").GetString());
        }

        hook.EmitCancelled();
        using (var doc = JsonDocument.Parse(messages.Last()))
        {
            Assert.Equal("shortcutCapture", doc.RootElement.GetProperty("type").GetString());
            var payload = doc.RootElement.GetProperty("payload");
            Assert.Equal("cancelled", payload.GetProperty("status").GetString());
        }

        await service.HandleCommandAsync("""{"version":1,"type":"stopShortcutCapture","payload":{}}""");
        Assert.Equal(1, hook.StopCount);
        Assert.False(hook.IsCapturing);
    }

    private sealed class FakeShortcutCaptureHook : IShortcutCaptureHook
    {
        public event Action<string>? ShortcutCaptured;
        public event Action<string>? CapturePreview;
        public event Action? CaptureCancelled;
        public bool IsCapturing { get; private set; }
        public int StartCount { get; private set; }
        public int StopCount { get; private set; }

        public void Start()
        {
            StartCount++;
            IsCapturing = true;
        }

        public void Stop()
        {
            StopCount++;
            IsCapturing = false;
        }

        public void EmitPreview(string preview) => CapturePreview?.Invoke(preview);

        public void EmitCaptured(string shortcut)
        {
            IsCapturing = false;
            ShortcutCaptured?.Invoke(shortcut);
        }

        public void EmitCancelled()
        {
            IsCapturing = false;
            CaptureCancelled?.Invoke();
        }

        public void Dispose() => Stop();
    }

    private sealed class InMemorySettingsStore : ISettingsStore
    {
        private AppSettings _settings = AppSettings.CreateDefault();
        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(_settings);
        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            _settings = settings;
            return Task.CompletedTask;
        }
    }
}
