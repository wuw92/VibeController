using System.Reflection;
using System.Text.Json;
using VibeController.App.Services;
using VibeController.Core.Devices;
using VibeController.Core.Domain;
using VibeController.Core.Execution;
using VibeController.Core.Mapping;
using VibeController.Core.Runtime;
using VibeController.Infrastructure.Settings;

namespace VibeController.Infrastructure.Tests.App;

public sealed class ControllerRuntimeServiceConfigurationTests
{
    [Fact]
    public async Task AppOverrides_InheritGlobalAndRemoveRedundantBindings()
    {
        var foreground = new Foreground { Process = "EDITOR" };
        await using var service = new ControllerRuntimeService(new RecordingSettingsStore(), foregroundAppService: foreground);
        await service.HandleCommandAsync(Command("updateMapping", new
        {
            app = "Editor.exe", mappings = new { a = "shortcut:Enter", x = "none", b = "shortcut:F9" },
        }));
        var configuration = BuildConfiguration(service);
        Assert.Equal("editor", configuration.ActiveApp);
        Assert.Equal(2, configuration.Overrides!["editor"].Count);
        Assert.Equal("none", configuration.Overrides["editor"]["x"]);
        Assert.Equal("shortcut:Ctrl+Alt+Shift+F12", configuration.Mappings["x"]);
        await service.HandleCommandAsync(Command("resetDefaults", new { app = "editor", control = "x" }));
        Assert.Single(BuildConfiguration(service).Overrides!["editor"]);
        await service.HandleCommandAsync(Command("updateMapping", new { b = "shortcut:F9" }));
        Assert.Empty(BuildConfiguration(service).Overrides!);
        Assert.Null(BuildConfiguration(service).ActiveApp);
    }

    [Fact]
    public async Task UndoGlobalReset_RestoresOverridesThatMatchedTheFactoryDefault()
    {
        await using var service = new ControllerRuntimeService(new RecordingSettingsStore(), foregroundAppService: new Foreground());
        await service.HandleCommandAsync(Command("updateMapping", new { a = "shortcut:F9" }));
        await service.HandleCommandAsync(Command("updateMapping", new { app = "editor", mappings = new { a = "shortcut:Enter" } }));
        await service.HandleCommandAsync(Command("resetDefaults", new { app = "" }));
        Assert.Empty(BuildConfiguration(service).Overrides!);
        await service.HandleCommandAsync(Command("resetDefaults", new { app = "", undo = true }));
        Assert.Equal("shortcut:F9", BuildConfiguration(service).Mappings["a"]);
        Assert.Equal("shortcut:Enter", BuildConfiguration(service).Overrides!["editor"]["a"]);
    }

    [Fact]
    public async Task AppSwitch_UpdatesExistingRuntimeWithoutReEmittingHeldPress()
    {
        var store = new RecordingSettingsStore();
        var foreground = new Foreground { Process = null };
        var adapter = new DisposableAdapter();
        var executor = new RecordingExecutor();
        var runtime = new ControllerRuntime(adapter, new ActionDispatcher(executor), store.Settings.Profile);
        await using var service = new ControllerRuntimeService(store, foregroundAppService: foreground);
        SetField(service, "_runtime", runtime);
        await service.HandleCommandAsync(Command("updateMapping", new { x = "shortcut:Ctrl+K" }));
        foreground.Process = "EDITOR";
        await service.HandleCommandAsync(Command("updateMapping", new
        {
            app = "editor", mappings = new { x = "shortcut:Ctrl+J" },
        }));
        var options = new RuntimeOptions(0, true, false, 0.12f,
            new ActionExecutionOptions(1, 1));
        await runtime.TickAsync(options, DateTimeOffset.UnixEpoch);
        Assert.Equal("J", Assert.Single(executor.Invocations).Action.Shortcut!.Key);
        foreground.Process = null;
        UpdateActiveProfile(service);
        var next = await runtime.TickAsync(options, DateTimeOffset.UnixEpoch.AddMilliseconds(16));
        Assert.Empty(next.InputEvents);
        Assert.Same(runtime, GetField<ControllerRuntime>(service, "_runtime"));
        Assert.False(adapter.Disposed);
    }

    private static void UpdateActiveProfile(ControllerRuntimeService service) =>
        service.GetType().GetMethod("UpdateActiveProfile", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(service, null);

    private sealed class Foreground : IForegroundAppService
    {
        public string? Process { get; set; }
        public string? GetForegroundProcess() => Process;
        public bool TryActivate(string processName) => false;
    }

    [Fact]
    public async Task MappingSaveAndReset_KeepRuntimeAndAdapterAndPersistAuthoritativeProfile()
    {
        var store = new RecordingSettingsStore();
        var adapter = new DisposableAdapter();
        var executor = new RecordingExecutor();
        var runtime = new ControllerRuntime(
            adapter,
            new ActionDispatcher(executor),
            store.Settings.Profile);
        await using var service = new ControllerRuntimeService(store, foregroundAppService: new Foreground());
        SetField(service, "_runtime", runtime);

        await service.HandleCommandAsync(Command("updateMapping", new
        {
            x = "shortcut:Ctrl+K",
            leftShoulder = "shortcut:Ctrl+Tab",
        }));

        Assert.Same(runtime, GetField<ControllerRuntime>(service, "_runtime"));
        Assert.False(adapter.Disposed);
        Assert.Equal("shortcut:Ctrl+K", BuildConfiguration(service).Mappings["x"]);
        Assert.Equal("shortcut:Ctrl+Tab", BuildConfiguration(service).Mappings["leftShoulder"]);
        var options = new RuntimeOptions(0, true, false, 0.12f,
            new ActionExecutionOptions(1, 1));
        await runtime.TickAsync(options, DateTimeOffset.UnixEpoch);
        Assert.Equal("K", Assert.Single(executor.Invocations).Action.Shortcut!.Key);

        await service.HandleCommandAsync(Command("resetDefaults", new { }));

        Assert.Same(runtime, GetField<ControllerRuntime>(service, "_runtime"));
        Assert.False(adapter.Disposed);
        await service.FlushSettingsAsync();
        Assert.Equal(1, store.SaveCount);
        var defaults = DefaultProfileFactory.Create().Mappings.ToDictionary(
            pair => pair.Key, pair => MappedActionCodec.Format(pair.Value));
        Assert.Equal(defaults, store.Settings.Profile.Mappings.ToDictionary(
            pair => pair.Key, pair => MappedActionCodec.Format(pair.Value)));
        Assert.Equal("shortcut:Ctrl+Alt+Shift+F12", BuildConfiguration(service).Mappings["x"]);
        // The held press is not re-emitted by a profile swap.
        var next = await runtime.TickAsync(options, DateTimeOffset.UnixEpoch.AddMilliseconds(16));
        Assert.Empty(next.InputEvents);
    }

    [Fact]
    public async Task ResetAlreadyDefaultProfile_StillAcknowledgesWithAuthoritativeConfiguration()
    {
        await using var service = new ControllerRuntimeService(new RecordingSettingsStore(), foregroundAppService: new Foreground());
        var messages = new List<string>();
        service.StateJsonReady += messages.Add;
        var now = DateTimeOffset.UnixEpoch;
        PublishTick(service, now, 1, connectionChanged: true);

        await service.HandleCommandAsync(Command("resetDefaults", new { }));
        PublishTick(service, now.AddMilliseconds(250), 1);

        Assert.Equal(2, messages.Count);
        using var first = JsonDocument.Parse(messages[0]);
        using var reset = JsonDocument.Parse(messages[1]);
        Assert.Equal(first.RootElement.GetProperty("payload").GetProperty("configuration").GetProperty("mappings").GetRawText(),
            reset.RootElement.GetProperty("payload").GetProperty("configuration").GetProperty("mappings").GetRawText());
    }

    [Fact]
    public async Task RuntimePublication_OmitsHotConfigurationButReplaysAndFlushesPendingChanges()
    {
        await using var service = new ControllerRuntimeService(new RecordingSettingsStore(), foregroundAppService: new Foreground());
        var messages = new List<string>();
        service.StateJsonReady += messages.Add;
        var now = DateTimeOffset.UnixEpoch;
        PublishTick(service, now, 1, connectionChanged: true);
        await service.HandleCommandAsync(Command("updateMapping", new { x = "none" }));
        PublishTick(service, now.AddMilliseconds(16), 2, hasInput: true);
        Assert.Equal(2, messages.Count);
        using (var initial = JsonDocument.Parse(messages[0]))
        {
            Assert.True(initial.RootElement.GetProperty("payload").TryGetProperty("configuration", out _));
        }
        using (var hot = JsonDocument.Parse(messages[1]))
        {
            Assert.False(hot.RootElement.GetProperty("payload").TryGetProperty("configuration", out _));
        }
        using (var replay = JsonDocument.Parse(service.CurrentStateJson!))
        {
            Assert.Equal(2u, replay.RootElement.GetProperty("payload").GetProperty("packetNumber").GetUInt32());
            Assert.True(replay.RootElement.GetProperty("payload").TryGetProperty("configuration", out _));
        }
        // A pending configuration change must flush even when input has stopped.
        PublishTick(service, now.AddMilliseconds(250), 2);
        Assert.Equal(3, messages.Count);
        using var configuration = JsonDocument.Parse(messages[2]);
        Assert.Equal("none", configuration.RootElement.GetProperty("payload")
            .GetProperty("configuration").GetProperty("mappings").GetProperty("x").GetString());
        PublishTick(service, now.AddMilliseconds(266), 3, hasInput: true);
        await service.HandleCommandAsync(Command("updateMapping", new { x = "shortcut:Enter" }));
        await service.HandleCommandAsync(Command("requestState", new { }));
        using var document = JsonDocument.Parse(messages[^1]);
        Assert.Equal(3u, document.RootElement.GetProperty("payload").GetProperty("packetNumber").GetUInt32());
        Assert.Equal("shortcut:Enter", document.RootElement.GetProperty("payload")
            .GetProperty("configuration").GetProperty("mappings").GetProperty("x").GetString());
    }

    private static string Command(string type, object payload) =>
        JsonSerializer.Serialize(new { version = 1, type, payload });

    private static void PublishTick(ControllerRuntimeService service, DateTimeOffset timestamp,
        uint packet, bool connectionChanged = false, bool hasInput = false)
    {
        var state = new RuntimeState(ControllerConnectionState.Connected, 0, true, false,
            packet, ControllerSnapshot.Empty);
        var result = new RuntimeTickResult(state, connectionChanged,
            hasInput ? [new InputEvent(ControllerControl.X, InputEdge.Pressed, 1, timestamp)] : [],
            []);
        service.GetType().GetMethod("PublishRuntimeState",
            BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(service,
                [result, timestamp, false]);
    }

    private static RuntimeConfigurationPayload BuildConfiguration(ControllerRuntimeService service) =>
        (RuntimeConfigurationPayload)service.GetType().GetMethod("BuildConfiguration",
            BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(service, null)!;

    private static void SetField(ControllerRuntimeService service, string name, object value) =>
        service.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(service, value);

    private static T GetField<T>(ControllerRuntimeService service, string name) =>
        (T)service.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(service)!;

    private sealed class RecordingSettingsStore : ISettingsStore
    {
        public AppSettings Settings { get; private set; } = AppSettings.CreateDefault();
        public int SaveCount { get; private set; }
        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Settings);
        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            Settings = settings;
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class DisposableAdapter : IControllerAdapter, IDisposable
    {
        public bool Disposed { get; private set; }
        public ControllerReadResult Read(int controllerIndex, ControllerSnapshot previous, float deadZone) =>
            new(true, controllerIndex, 1, ControllerSnapshot.Empty.With(ControllerControl.X, 1));
        public void Dispose() => Disposed = true;
    }

    private sealed class RecordingExecutor : IActionExecutor
    {
        public List<ActionInvocation> Invocations { get; } = [];
        public Task ExecuteAsync(ActionInvocation invocation, ActionExecutionOptions options,
            CancellationToken cancellationToken = default)
        {
            Invocations.Add(invocation);
            return Task.CompletedTask;
        }
    }
}
