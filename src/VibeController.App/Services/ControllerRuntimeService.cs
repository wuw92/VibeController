using System.Diagnostics;
using System.IO;
using System.Text.Json;
using VibeController.Core.Devices;
using VibeController.Core.Domain;
using VibeController.Core.Execution;
using VibeController.Core.Mapping;
using VibeController.Core.Runtime;
using VibeController.Infrastructure.Codex;
using VibeController.Infrastructure.Settings;
using VibeController.Infrastructure.Windows;

namespace VibeController.App.Services;

public sealed class ControllerRuntimeService : IAsyncDisposable
{
    private static readonly TimeSpan IntegrationPollInterval = TimeSpan.FromMilliseconds(250);
    private readonly ISettingsStore _settingsStore;
    private readonly IAudioInputDetector _audioInputDetector;
    private readonly CodexActivityStore _codexActivityStore;
    private readonly CodexHookInstaller _codexHookInstaller;
    private readonly IRc901aRawInputSource? _rc901aRawInputSource;
    private readonly IShortcutCaptureHook? _shortcutCaptureHook;
    private readonly object _rc901aLearningGate = new();
    private readonly Rc901aLearningSession _rc901aLearning = new();
    private bool _rc901aInputSubscribed;
    private Rc901aUnknownInputSignal? _lastUnknownRc901aInput;
    private CancellationTokenSource? _rc901aLearningSaveCancellation;
    private readonly IForegroundAppService _foregroundAppService;
    private RecentActionPayload? _recentAction;
    private string? _activeApp;
    private AppSettings? _runtimeSettings;
    private (string? App, AppSettings Settings)? _beforeReset;
    private readonly CancellationTokenSource _cancellation = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly SemaphoreSlim _settingsWriteGate = new(1, 1);
    private AppSettings _settings = AppSettings.CreateDefault();
    private bool _settingsSavePending;
    private Task? _settingsSaveTask;
    private ControllerRuntime? _runtime;
    private IControllerLightbar? _lightbar;
    private Rc901aControllerAdapter? _rc901aAdapter;
    private Task? _loop;
    private bool _testMode;
    private string? _lastJson;
    private string? _lastRuntimeJson;
    private RuntimeStatePayload? _lastPayload;
    private RuntimeConfigurationPayload? _lastConfiguration;
    private DateTimeOffset _nextConfigurationPublish = DateTimeOffset.MinValue;
    private bool _stateDirty = true;
    private long _configurationRevision;
    private long _publishedConfigurationRevision;
    private DateTimeOffset _nextIntegrationPoll = DateTimeOffset.MinValue;
    private CodexActivityLightbarAnimation _lightbarAnimation = new();
    private MicrophoneStatus _microphoneStatus = new(
        MicrophoneDetectionState.Error,
        null,
        [],
        false,
        "尚未检测 Windows 录音设备");
    private CodexHookRegistrationStatus _codexHookStatus = new(
        Enabled: false,
        Installed: false,
        ErrorMessage: null);
    private CodexActivityStatus _codexActivity = new(
        CodexActivityState.Idle,
        LastEventAt: null,
        ActiveSessionCount: 0);
    private Rc901aStatus _rc901aStatus = Rc901aStatus.Idle;
    private IReadOnlyList<string> _runningProcesses = [];

    public event Action<string>? StateJsonReady;
    public event Action<bool, string?>? StatusSummaryChanged;

    public ControllerRuntimeService(
        ISettingsStore settingsStore,
        IRc901aRawInputSource? rc901aRawInputSource = null,
        IForegroundAppService? foregroundAppService = null,
        IShortcutCaptureHook? shortcutCaptureHook = null)
    {
        _settingsStore = settingsStore;
        _foregroundAppService = foregroundAppService ?? new ForegroundAppService();
        _rc901aRawInputSource = rc901aRawInputSource;
        _shortcutCaptureHook = shortcutCaptureHook;
        if (_shortcutCaptureHook is not null)
        {
            _shortcutCaptureHook.ShortcutCaptured += OnShortcutCaptured;
            _shortcutCaptureHook.CapturePreview += OnShortcutCapturePreview;
            _shortcutCaptureHook.CaptureCancelled += OnShortcutCaptureCancelled;
        }
        var localDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VibeController");
        _audioInputDetector = new WindowsAudioInputDetector();
        _codexActivityStore = new CodexActivityStore(
            Path.Combine(localDataDirectory, CodexActivityStore.StateFileName));
        _codexHookInstaller = new CodexHookInstaller(Path.Combine(
            CodexHomeLocator.GetCurrent(),
            "hooks.json"));
    }

    public string? CurrentStateJson => _lastJson ??= SerializeReplay();

    public Task ToggleMappingAsync() => HandleCommandAsync(JsonSerializer.Serialize(new
    {
        version = 1,
        type = "setMappingEnabled",
        payload = new { enabled = !_settings.MappingEnabled },
    }));

    public async Task StartAsync()
    {
        _settings = await _settingsStore.LoadAsync(_cancellation.Token);
        RefreshIntegrations();
        SubscribeToRc901aInput();
        RebuildRuntime();
        _loop = RunLoopAsync(_cancellation.Token);
    }

    public async Task HandleCommandAsync(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (!root.TryGetProperty("version", out var version) || version.GetInt32() != 1 ||
            !root.TryGetProperty("type", out var typeElement))
        {
            return;
        }

        var type = typeElement.GetString();
        var payload = root.TryGetProperty("payload", out var value) ? value : default;
        var requestId = root.TryGetProperty("requestId", out var request) ? request.GetString() : null;
        CommandResultPayload? commandResult = null;

        if (string.Equals(
                type,
                "confirmRc901aLearning",
                StringComparison.Ordinal))
        {
            await ConfirmRc901aLearningAsync(payload);
            return;
        }

        var serializesSettingsWrite = CommandWritesSettings(type) &&
            type is not ("updateMapping" or "updateSettings" or "resetDefaults");
        if (serializesSettingsWrite)
        {
            await _settingsWriteGate.WaitAsync(_cancellation.Token);
        }

        try
        {
            await _gate.WaitAsync(_cancellation.Token);
            try
            {
                switch (type)
                {
                    case "setMappingEnabled":
                        _settings = _settings with { MappingEnabled = payload.GetProperty("enabled").GetBoolean() };
                        _stateDirty = true;
                        StatusSummaryChanged?.Invoke(_settings.MappingEnabled, _activeApp);
                        await _settingsStore.SaveAsync(_settings, _cancellation.Token);
                        break;
                    case "setTestMode":
                        _testMode = payload.GetProperty("enabled").GetBoolean();
                        _stateDirty = true;
                        break;
                    case "updateSettings":
                        UpdateSettings(payload);
                        break;
                    case "updateMapping":
                        UpdateMapping(payload);
                        break;
                    case "resetDefaults":
                        UpdateMapping(payload, reset: true);
                        break;
                    case "requestState":
                        PublishCurrent();
                        break;
                    case "refreshIntegrations":
                        RefreshIntegrations();
                        break;
                    case "refreshRunningProcesses":
                        _runningProcesses = _foregroundAppService.GetRunningProcesses();
                        _stateDirty = true;
                        break;
                    case "refreshRc901a":
                        if (_rc901aAdapter is not null)
                        {
                            await _rc901aAdapter.RefreshAsync(_cancellation.Token);
                        }
                        break;
                    case "clearRc901aSamples":
                        _rc901aAdapter?.ClearSamples();
                        break;
                    case "startRc901aLearning":
                        StartRc901aLearning(payload);
                        break;
                    case "retryRc901aLearning":
                        RetryRc901aLearning(payload);
                        break;
                    case "cancelRc901aLearning":
                        CancelRc901aLearning(payload);
                        break;
                    case "resetRc901aLearnedBindings":
                        await ResetRc901aLearnedBindingsAsync();
                        break;
                    case "startShortcutCapture":
                        _shortcutCaptureHook?.Start();
                        break;
                    case "stopShortcutCapture":
                        _shortcutCaptureHook?.Stop();
                        break;
                }
                if (requestId is not null)
                    commandResult = new(requestId, true, BuildConfiguration());
            }
            catch (Exception exception) when (requestId is not null && exception is not OperationCanceledException)
            {
                commandResult = new(requestId, false, BuildConfiguration(), exception.Message);
            }
            finally
            {
                _gate.Release();
            }
        }
        finally
        {
            if (serializesSettingsWrite)
            {
                _settingsWriteGate.Release();
            }
        }
        if (commandResult is not null)
            StateJsonReady?.Invoke(BridgeJson.Serialize(new BridgeMessage<CommandResultPayload>(1, "commandResult", commandResult)));
    }

    private static bool CommandWritesSettings(string? type) =>
        type is
            "setMappingEnabled" or
            "updateSettings" or
            "updateMapping" or
            "resetDefaults" or
            "resetRc901aLearnedBindings";

    public void PublishCurrent()
    {
        if (_lastPayload is not null)
        {
            // Explicit replay must be self-contained even after input-only messages.
            _lastConfiguration = BuildConfiguration();
            _lastJson = SerializeReplay();
            StateJsonReady?.Invoke(_lastJson!);
        }
    }

    private string? SerializeReplay() => _lastPayload is null ? null :
        BridgeJson.Serialize(new BridgeMessage<RuntimeStatePayload>(
            1, "runtimeState", _lastPayload with { Configuration = _lastConfiguration }));

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(16));
        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                if (_runtime is null) continue;
                var timestamp = DateTimeOffset.UtcNow;
                UpdateActiveProfile();
                if (ExpireRc901aLearning(timestamp))
                {
                    _rc901aAdapter?.ResetInputState();
                }
                var result = await _runtime.TickAsync(
                    CreateOptions(),
                    timestamp,
                    cancellationToken);
                if (result.State.ConnectionState ==
                        ControllerConnectionState.Disconnected &&
                    DisconnectRc901aLearning())
                {
                    _rc901aAdapter?.ResetInputState();
                }
                var integrationChanged = PollIntegrations(timestamp);
                ApplyLightbarColor(timestamp);
                PublishRuntimeState(result, timestamp, integrationChanged);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
            }
            finally
            {
                _gate.Release();
            }
        }
    }

    private void PublishRuntimeState(
        RuntimeTickResult result,
        DateTimeOffset timestamp,
        bool integrationChanged)
    {
        var configurationRevision = Interlocked.Read(ref _configurationRevision);
        var publishConfiguration = _lastConfiguration is null ||
            ((_stateDirty || integrationChanged ||
              configurationRevision != _publishedConfigurationRevision) &&
             timestamp >= _nextConfigurationPublish);
        if (integrationChanged) _stateDirty = true;
        if (!publishConfiguration &&
            !result.ConnectionChanged &&
            result.InputEvents.Count == 0)
        {
            return;
        }
        if (publishConfiguration)
        {
            _lastConfiguration = BuildConfiguration();
            _publishedConfigurationRevision = configurationRevision;
            _nextConfigurationPublish = timestamp.Add(IntegrationPollInterval);
            _stateDirty = false;
        }
        _recentAction = BuildRecentAction(result) ?? _recentAction;
        var message = BridgeMessageFactory.RuntimeState(
            result.State,
            null,
            publishConfiguration ? _lastConfiguration : null,
            _recentAction);
        var json = BridgeJson.Serialize(message);
        if (publishConfiguration || !string.Equals(json, _lastRuntimeJson, StringComparison.Ordinal))
        {
            _lastRuntimeJson = json;
            _lastPayload = message.Payload;
            _lastJson = null;
            StateJsonReady?.Invoke(json);
        }
    }

    private RuntimeOptions CreateOptions() => new(
        _settings.ActiveControllerIndex,
        _settings.MappingEnabled && !IsRc901aLearningActive(),
        _testMode,
        _settings.DeadZone,
        new ActionExecutionOptions(
            _settings.MouseSpeed,
            _settings.ScrollSpeed),
        _settings.RepeatDelayMilliseconds,
        _settings.RepeatIntervalMilliseconds);

    private void RebuildRuntime()
    {
        if (_rc901aAdapter is not null)
        {
            _rc901aAdapter.StatusChanged -= OnRc901aStatusChanged;
            _rc901aAdapter = null;
        }
        _runtime?.Dispose();
        var executor = new WindowsActionExecutor(new WindowsInputApi(), _foregroundAppService);
        var adapter = WindowsControllerAdapterFactory.Create(
            _settings.ControllerType,
            _rc901aRawInputSource,
            _settings.Rc901aLearnedBindings);
        _rc901aAdapter = adapter as Rc901aControllerAdapter;
        _rc901aStatus = _rc901aAdapter?.CurrentStatus ?? Rc901aStatus.Idle;
        if (_rc901aAdapter is not null)
        {
            _rc901aAdapter.StatusChanged += OnRc901aStatusChanged;
            if (IsRc901aLearningActive())
            {
                _rc901aAdapter.ResetInputState();
            }
        }
        _lightbar = adapter as IControllerLightbar;
        _lightbarAnimation = new CodexActivityLightbarAnimation();
        _runtime = new ControllerRuntime(
            adapter,
            new ActionDispatcher(executor),
            _settings.Profile);
        _runtimeSettings = null;
        UpdateActiveProfile();
    }

    private void OnRc901aStatusChanged(Rc901aStatus status)
    {
        _rc901aStatus = status;
        Interlocked.Increment(ref _configurationRevision);
        _stateDirty = true;
        if (status.ConnectionState is not (
                Rc901aConnectionState.Connected or
                Rc901aConnectionState.ConnectedLimited) &&
            DisconnectRc901aLearning())
        {
            _rc901aAdapter?.ResetInputState();
        }
    }

    private void StartRc901aLearning(JsonElement payload)
    {
        if (_rc901aRawInputSource is null ||
            _settings.ControllerType != ControllerType.TclRc901a ||
            !IsRc901aConnected(_rc901aStatus) ||
            !TryGetControl(payload, out var target))
        {
            return;
        }
        var compatibilityOverride =
            payload.TryGetProperty(
                "compatibilityOverride",
                out var compatibilityOverrideElement) &&
            compatibilityOverrideElement.ValueKind == JsonValueKind.True;
        var now = DateTimeOffset.UtcNow;
        if (ExpireRc901aLearning(now))
        {
            _rc901aAdapter?.ResetInputState(now);
        }

        string? sessionId;
        lock (_rc901aLearningGate)
        {
            sessionId = _rc901aLearning.Start(
                target,
                now,
                compatibilityOverride);
        }

        if (sessionId is null)
        {
            return;
        }

        _rc901aAdapter?.ResetInputState(now);
        _stateDirty = true;
    }

    private async Task ConfirmRc901aLearningAsync(JsonElement payload)
    {
        if (!TryGetSessionId(payload, out var sessionId))
        {
            return;
        }

        await _settingsWriteGate.WaitAsync(_cancellation.Token);
        CancellationTokenSource? saveCancellation = null;
        AppSettings? previousSettings = null;
        AppSettings? nextSettings = null;
        try
        {
            await _gate.WaitAsync(_cancellation.Token);
            try
            {
                var now = DateTimeOffset.UtcNow;
                if (ExpireRc901aLearning(now))
                {
                    _rc901aAdapter?.ResetInputState(now);
                    return;
                }
                if (!IsRc901aConnected(_rc901aStatus))
                {
                    if (DisconnectRc901aLearning())
                    {
                        _rc901aAdapter?.ResetInputState(now);
                    }
                    return;
                }

                Rc901aInputBinding? binding;
                lock (_rc901aLearningGate)
                {
                    if (!IsRc901aConnected(_rc901aStatus) ||
                        !_rc901aLearning.TryBeginSave(sessionId, out binding))
                    {
                        return;
                    }
                    saveCancellation =
                        CancellationTokenSource.CreateLinkedTokenSource(
                            _cancellation.Token);
                    _rc901aLearningSaveCancellation = saveCancellation;
                }

                _rc901aAdapter?.ResetInputState(now);
                _stateDirty = true;
                previousSettings = _settings;
                nextSettings = _settings with
                {
                    Rc901aLearnedBindings = Rc901aInputBindings.Upsert(
                        _settings.Rc901aLearnedBindings,
                        binding!),
                };
            }
            finally
            {
                _gate.Release();
            }

            try
            {
                await _settingsStore.SaveAsync(
                    nextSettings!,
                    saveCancellation!.Token);

                var commitAccepted = false;
                var abandonedCurrentSave = false;
                await _gate.WaitAsync(_cancellation.Token);
                try
                {
                    lock (_rc901aLearningGate)
                    {
                        if (_rc901aLearning.CanCompleteSave(sessionId) &&
                            IsRc901aConnected(_rc901aStatus))
                        {
                            commitAccepted =
                                _rc901aLearning.CompleteSave(sessionId);
                            if (commitAccepted)
                            {
                                _settings = _settings with { Rc901aLearnedBindings = nextSettings!.Rc901aLearnedBindings };
                            }
                        }
                        else
                        {
                            abandonedCurrentSave =
                                _rc901aLearning.Cancel(sessionId);
                        }
                    }

                    if (commitAccepted)
                    {
                        RebuildRuntime();
                    }
                    if (commitAccepted || abandonedCurrentSave)
                    {
                        _rc901aAdapter?.ResetInputState();
                        _stateDirty = true;
                    }
                }
                finally
                {
                    _gate.Release();
                }

                if (!commitAccepted)
                {
                    await RestoreRc901aSettingsAsync(previousSettings!);
                }
            }
            catch (OperationCanceledException) when (
                saveCancellation!.IsCancellationRequested &&
                !_cancellation.IsCancellationRequested)
            {
                await RestoreRc901aSettingsAsync(previousSettings!);
            }
            catch
            {
                await AbortRc901aLearningSaveAsync(sessionId);
                throw;
            }
        }
        finally
        {
            if (saveCancellation is not null)
            {
                ClearRc901aLearningSaveCancellation(saveCancellation);
            }
            _settingsWriteGate.Release();
        }
    }

    private async Task AbortRc901aLearningSaveAsync(string sessionId)
    {
        await _gate.WaitAsync(_cancellation.Token);
        try
        {
            var aborted = false;
            lock (_rc901aLearningGate)
            {
                aborted = _rc901aLearning.Cancel(sessionId);
            }
            if (aborted)
            {
                _rc901aAdapter?.ResetInputState();
                _stateDirty = true;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private void RetryRc901aLearning(JsonElement payload)
    {
        if (!TryGetSessionId(payload, out var sessionId))
        {
            return;
        }
        var now = DateTimeOffset.UtcNow;
        if (ExpireRc901aLearning(now))
        {
            _rc901aAdapter?.ResetInputState(now);
            return;
        }

        bool retried;
        lock (_rc901aLearningGate)
        {
            retried = _rc901aLearning.Retry(
                sessionId,
                now);
        }

        if (!retried)
        {
            return;
        }

        _rc901aAdapter?.ResetInputState(now);
        _stateDirty = true;
    }

    private void CancelRc901aLearning(JsonElement payload)
    {
        if (!TryGetSessionId(payload, out var sessionId))
        {
            return;
        }

        bool cancelled;
        lock (_rc901aLearningGate)
        {
            cancelled = _rc901aLearning.Cancel(sessionId);
            if (cancelled)
            {
                _rc901aLearningSaveCancellation?.Cancel();
            }
        }

        if (!cancelled)
        {
            return;
        }

        _rc901aAdapter?.ResetInputState();
        _stateDirty = true;
    }

    private async Task ResetRc901aLearnedBindingsAsync()
    {
        if (_settings.Rc901aLearnedBindings.Count == 0)
        {
            return;
        }

        var nextSettings = _settings with
        {
            Rc901aLearnedBindings = [],
        };
        await _settingsStore.SaveAsync(
            nextSettings,
            _cancellation.Token);
        _settings = nextSettings;
        Interlocked.Increment(ref _configurationRevision);
        _rc901aAdapter?.ResetInputState();
        RebuildRuntime();
        _stateDirty = true;
    }

    private Task RestoreRc901aSettingsAsync(AppSettings settings) =>
        _settingsStore.SaveAsync(settings, _cancellation.Token);

    private void ClearRc901aLearningSaveCancellation(
        CancellationTokenSource saveCancellation)
    {
        lock (_rc901aLearningGate)
        {
            if (ReferenceEquals(
                    _rc901aLearningSaveCancellation,
                    saveCancellation))
            {
                _rc901aLearningSaveCancellation = null;
            }
        }
        saveCancellation.Dispose();
    }

    private static bool TryGetControl(
        JsonElement payload,
        out ControllerControl control)
    {
        control = default;
        return payload.ValueKind == JsonValueKind.Object &&
               payload.TryGetProperty("control", out var element) &&
               element.ValueKind == JsonValueKind.String &&
               TryControl(element.GetString() ?? string.Empty, out control);
    }

    private static bool TryGetSessionId(
        JsonElement payload,
        out string sessionId)
    {
        sessionId = string.Empty;
        if (payload.ValueKind != JsonValueKind.Object ||
            !payload.TryGetProperty("sessionId", out var element) ||
            element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        sessionId = element.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(sessionId);
    }

    private static bool IsRc901aConnected(Rc901aStatus status) =>
        status.ConnectionState is
            Rc901aConnectionState.Connected or
            Rc901aConnectionState.ConnectedLimited;

    private void UpdateSettings(JsonElement payload)
    {
        var previousControllerType = _settings.ControllerType;
        var previousLightbarEnabled = _settings.CodexLightbarEnabled;
        var controllerType = previousControllerType;
        if (payload.TryGetProperty("controllerType", out var controllerTypeElement) &&
            Enum.TryParse<ControllerType>(
                controllerTypeElement.GetString(),
                ignoreCase: true,
                out var parsedControllerType))
        {
            controllerType = parsedControllerType;
        }

        var nextSettings = _settings with
        {
            ControllerType = controllerType,
            StartWithWindows = payload.GetProperty("startWithWindows").GetBoolean(),
            DeadZone = MathF.Round(payload.GetProperty("deadZone").GetSingle(), 2),
            MouseSpeed = MathF.Round(payload.GetProperty("mouseSpeed").GetSingle() / 3.5f, 2),
            ScrollSpeed = MathF.Round(payload.GetProperty("scrollSpeed").GetSingle() / 6.25f, 2),
            ActiveControllerIndex = payload.GetProperty("activeControllerIndex").GetInt32(),
            CodexLightbarEnabled = payload.TryGetProperty("codexLightbarEnabled", out var lightbarEnabled)
                ? lightbarEnabled.GetBoolean()
                : previousLightbarEnabled,
        };
        var previousStartWithWindows = _settings.StartWithWindows;
        _settings = nextSettings;
        Interlocked.Increment(ref _configurationRevision);
        if (controllerType != previousControllerType && DisconnectRc901aLearning())
            _rc901aAdapter?.ResetInputState();
        _stateDirty = true;

        UpdateActiveProfile();
        if (controllerType != previousControllerType)
        {
            RebuildRuntime();
        }

        if (_settings.CodexLightbarEnabled != previousLightbarEnabled)
        {
            ConfigureCodexHooks();
        }

        var executablePath = Environment.ProcessPath;
        if (executablePath is not null && previousStartWithWindows != _settings.StartWithWindows)
        {
            new StartupManager().SetEnabled(_settings.StartWithWindows, executablePath);
        }
        QueueSettingsSave();
    }

    private void UpdateMapping(JsonElement payload, bool reset = false)
    {
        var app = payload.TryGetProperty("app", out var name) && name.GetString() is { Length: > 0 } text
            ? MappedActionCodec.NormalizeProcess(text) ?? throw new InvalidOperationException("请输入进程名")
            : null;
        if (reset && payload.TryGetProperty("undo", out var undo) && undo.GetBoolean())
        {
            if (_beforeReset is not { } previous || previous.App != app)
                throw new InvalidOperationException("没有可撤销的重置");
            _settings = _settings with { Profile = previous.Settings.Profile, Overrides = previous.Settings.Overrides };
            _beforeReset = null;
        }
        else if (reset)
        {
            var before = _settings;
            var defaults = app is null ? DefaultProfileFactory.Create() : _settings.Profile;
            if (payload.TryGetProperty("control", out var item))
            {
                if (!TryControl(item.GetString() ?? "", out var key) || !defaults.TryGetAction(key, out var value))
                    throw new InvalidOperationException("无法重置该按键");
                _settings = _settings.WithMappings(app, new Dictionary<ControllerControl, MappedAction> { [key] = value });
            }
            else _settings = app is null ? _settings.WithMappings(null, defaults.Mappings)
                : _settings with { Overrides = _settings.Overrides.Remove(app) };
            _beforeReset = (app, before);
        }
        else
        {
            var mappings = new Dictionary<ControllerControl, MappedAction>();
            var values = payload.TryGetProperty("mappings", out var nested) ? nested : payload;
            foreach (var property in values.EnumerateObject())
            {
                if (!TryControl(property.Name, out var control) ||
                    !MappedActionCodec.TryParse(property.Value.GetString(), out var action))
                    throw new InvalidOperationException("无效的按键或操作");
                if (!MappingEngine.AllowsAction(control, action.Kind))
                    throw new InvalidOperationException("该按键不支持此操作");
                if (action.Kind == MappedActionKind.KeyboardShortcut)
                    _ = KeyboardInputBuilder.Build(action.Shortcut!);
                mappings[control] = action;
            }
            _settings = _settings.WithMappings(app, mappings);
            _beforeReset = null;
        }
        _stateDirty = true;
        UpdateActiveProfile();
        Interlocked.Increment(ref _configurationRevision);
        QueueSettingsSave();
    }

    private void QueueSettingsSave()
    {
        _settingsSavePending = true;
        _settingsSaveTask ??= PersistSettingsAsync();
    }

    public Task FlushSettingsAsync() => _settingsSaveTask ?? Task.CompletedTask;

    private async Task PersistSettingsAsync()
    {
        while (true)
        {
            await Task.Delay(200).ConfigureAwait(false);
            await _settingsWriteGate.WaitAsync().ConfigureAwait(false);
            try
            {
                await _gate.WaitAsync().ConfigureAwait(false);
                AppSettings snapshot;
                try { snapshot = _settings; _settingsSavePending = false; }
                finally { _gate.Release(); }
                string? error = null;
                try { await _settingsStore.SaveAsync(snapshot, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    error = exception.Message;
                }
                StateJsonReady?.Invoke(BridgeJson.Serialize(new BridgeMessage<SettingsPersistencePayload>(
                    1, "settingsPersistence", new(error))));
            }
            finally { _settingsWriteGate.Release(); }

            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!_settingsSavePending) { _settingsSaveTask = null; return; }
            }
            finally { _gate.Release(); }
        }
    }

    private void UpdateActiveProfile()
    {
        var app = !_settings.Overrides.IsEmpty && _foregroundAppService.GetForegroundProcess() is { } process
            && _settings.Overrides.TryGetKey(process, out var key) ? key : null;
        if (_activeApp == app && ReferenceEquals(_runtimeSettings, _settings)) return;
        _stateDirty = true;
        var appChanged = _activeApp != app || _runtimeSettings is null;
        _activeApp = app;
        _runtimeSettings = _settings;
        _runtime?.UpdateProfile(app is null ? _settings.Profile : _settings.Profile.WithMappings(_settings.Overrides[app]));
        if (appChanged)
        {
            StatusSummaryChanged?.Invoke(_settings.MappingEnabled, _activeApp);
        }
    }

    private RecentActionPayload? BuildRecentAction(RuntimeTickResult result)
    {
        var dispatch = result.DispatchResults.LastOrDefault();
        if (dispatch?.Invocation is { } invocation)
        {
            if (invocation.Input.Edge == InputEdge.Changed && MathF.Abs(invocation.Input.Value) < 0.001f) return null;
            return new(FormatControl(invocation.Input.Control), MappedActionCodec.Format(invocation.Action),
                dispatch.Status.ToString().ToLowerInvariant(), dispatch.Message, _settings.ControllerType);
        }
        var input = result.InputEvents.LastOrDefault(item => item.Edge != InputEdge.Released &&
            (item.Edge != InputEdge.Changed || MathF.Abs(item.Value) >= 0.001f));
        if (input is null) return null;
        var status = result.State.TestMode ? "test" : !result.State.MappingEnabled ? "paused" : "unmapped";
        var message = status switch
        {
            "test" => "仅检测输入，未执行操作",
            "paused" => "映射已暂停，未执行操作",
            _ => "未绑定可执行操作",
        };
        return new(FormatControl(input.Control), null, status, message, _settings.ControllerType);
    }

    private void RefreshIntegrations()
    {
        var timestamp = DateTimeOffset.UtcNow;
        _microphoneStatus = _audioInputDetector.Detect();
        _runningProcesses = _foregroundAppService.GetRunningProcesses();
        ConfigureCodexHooks();

        _codexActivity = _codexActivityStore.ReadStatus(timestamp);
        _nextIntegrationPoll = timestamp.Add(IntegrationPollInterval);
        _stateDirty = true;
        _lightbarAnimation = new CodexActivityLightbarAnimation();
        ApplyLightbarColor(timestamp);
    }

    private void ConfigureCodexHooks()
    {
        var executablePath = Environment.ProcessPath ?? string.Empty;
        _codexHookStatus = _codexHookInstaller.SetEnabled(
            _settings.CodexLightbarEnabled,
            executablePath);
        _stateDirty = true;
        if (!_settings.CodexLightbarEnabled)
        {
            _lightbar?.SetLightbarColor(new ControllerLightbarColor(0, 0, 0));
            _lightbarAnimation = new CodexActivityLightbarAnimation();
        }
        else
        {
            _lightbarAnimation = new CodexActivityLightbarAnimation();
            ApplyLightbarColor(DateTimeOffset.UtcNow);
        }
    }

    private bool PollIntegrations(DateTimeOffset timestamp)
    {
        if (timestamp < _nextIntegrationPoll)
        {
            return false;
        }

        _nextIntegrationPoll = timestamp.Add(IntegrationPollInterval);
        var activity = _codexActivityStore.ReadStatus(timestamp);
        if (activity == _codexActivity)
        {
            return false;
        }

        _codexActivity = activity;
        return true;
    }

    private void ApplyLightbarColor(DateTimeOffset timestamp)
    {
        if (!_settings.CodexLightbarEnabled || _lightbar is null)
        {
            return;
        }

        var color = _lightbarAnimation.GetNextColor(
            _codexActivity.State,
            timestamp);
        if (color is not { } nextColor)
        {
            return;
        }

        _lightbar.SetLightbarColor(nextColor);
    }

    private RuntimeConfigurationPayload BuildConfiguration()
    {
        return new RuntimeConfigurationPayload(
            _settings.ControllerType,
            _settings.ActiveControllerIndex,
            _settings.MouseSpeed * 3.5f,
            _settings.ScrollSpeed * 6.25f,
            _settings.DeadZone,
            _settings.StartWithWindows,
            FormatMappings(_settings.Profile.Mappings),
            _settings.CodexLightbarEnabled,
            _microphoneStatus,
            _codexHookStatus,
            _codexActivity,
            _rc901aStatus,
            BuildRc901aInputStatus(),
            _settings.Overrides.ToDictionary(pair => pair.Key, pair => FormatMappings(pair.Value)),
            _activeApp,
            Interlocked.Read(ref _configurationRevision),
            _runningProcesses);
    }

    private static IReadOnlyDictionary<string, string> FormatMappings(
        IReadOnlyDictionary<ControllerControl, MappedAction> mappings) =>
        mappings.ToDictionary(pair => FormatControl(pair.Key), pair => MappedActionCodec.Format(pair.Value));

    private static bool TryControl(string name, out ControllerControl control)
    {
        var normalized = name switch
        {
            "leftShoulder" => "LeftBumper",
            "rightShoulder" => "RightBumper",
            _ => name,
        };
        return Enum.TryParse(normalized, ignoreCase: true, out control) && Enum.IsDefined(control);
    }

    private static string FormatControl(ControllerControl control) => control switch
    {
        ControllerControl.LeftBumper => "leftShoulder",
        ControllerControl.RightBumper => "rightShoulder",
        _ => char.ToLowerInvariant(control.ToString()[0]) + control.ToString()[1..],
    };

    private void SubscribeToRc901aInput()
    {
        if (_rc901aRawInputSource is null || _rc901aInputSubscribed)
        {
            return;
        }

        _rc901aRawInputSource.InputReceived += OnRc901aInputReceived;
        _rc901aInputSubscribed = true;
    }

    private void UnsubscribeFromRc901aInput()
    {
        if (_rc901aRawInputSource is null || !_rc901aInputSubscribed)
        {
            return;
        }

        _rc901aRawInputSource.InputReceived -= OnRc901aInputReceived;
        _rc901aInputSubscribed = false;
    }

    private void OnRc901aInputReceived(Rc901aRawInputEvent input)
    {
        var effectiveBindings = GetEffectiveRc901aBindings();
        var recordUnknown = input.IsPressed && effectiveBindings.All(item =>
            item.Kind != input.Kind || item.Code != input.Code);
        bool learningChanged;
        lock (_rc901aLearningGate)
        {
            if (recordUnknown)
            {
                _lastUnknownRc901aInput = new Rc901aUnknownInputSignal(
                    input.Kind, input.Code, input.Timestamp);
            }
            learningChanged = _rc901aLearning.ObserveInput(input, effectiveBindings);
        }

        if (recordUnknown || learningChanged)
        {
            Interlocked.Increment(ref _configurationRevision);
            _stateDirty = true;
        }
    }

    private bool ExpireRc901aLearning(DateTimeOffset now)
    {
        lock (_rc901aLearningGate)
        {
            if (!_rc901aLearning.Expire(now)) return false;
            _rc901aLearningSaveCancellation?.Cancel();
        }
        _stateDirty = true;
        return true;
    }

    private bool DisconnectRc901aLearning()
    {
        lock (_rc901aLearningGate)
        {
            if (!_rc901aLearning.Disconnect()) return false;
            _rc901aLearningSaveCancellation?.Cancel();
        }
        _stateDirty = true;
        return true;
    }

    private bool IsRc901aLearningActive()
    {
        lock (_rc901aLearningGate)
        {
            return _rc901aLearning.IsActive;
        }
    }

    private Rc901aInputStatus? BuildRc901aInputStatus()
    {
        if (_rc901aRawInputSource is null) return null;
        lock (_rc901aLearningGate)
        {
            return new Rc901aInputStatus(
                GetEffectiveRc901aBindings(),
                _lastUnknownRc901aInput,
                _rc901aLearning.Status);
        }
    }

    private IReadOnlyList<Rc901aInputBinding> GetEffectiveRc901aBindings() =>
        Rc901aInputBindings.CombineWithVerifiedDefaults(_settings.Rc901aLearnedBindings);

    private void OnShortcutCaptured(string shortcut)
    {
        StateJsonReady?.Invoke(BridgeJson.Serialize(
            new BridgeMessage<ShortcutCapturePayload>(
                1,
                "shortcutCapture",
                new ShortcutCapturePayload("captured", shortcut))));
    }

    private void OnShortcutCapturePreview(string preview)
    {
        StateJsonReady?.Invoke(BridgeJson.Serialize(
            new BridgeMessage<ShortcutCapturePayload>(
                1,
                "shortcutCapture",
                new ShortcutCapturePayload("preview", preview))));
    }

    private void OnShortcutCaptureCancelled()
    {
        StateJsonReady?.Invoke(BridgeJson.Serialize(
            new BridgeMessage<ShortcutCapturePayload>(
                1,
                "shortcutCapture",
                new ShortcutCapturePayload("cancelled"))));
    }

    public async ValueTask DisposeAsync()
    {
        if (_shortcutCaptureHook is not null)
        {
            _shortcutCaptureHook.ShortcutCaptured -= OnShortcutCaptured;
            _shortcutCaptureHook.CapturePreview -= OnShortcutCapturePreview;
            _shortcutCaptureHook.CaptureCancelled -= OnShortcutCaptureCancelled;
            _shortcutCaptureHook.Stop();
        }
        UnsubscribeFromRc901aInput();
        _cancellation.Cancel();
        await FlushSettingsAsync();
        if (_loop is not null)
        {
            try { await _loop; } catch (OperationCanceledException) { }
        }
        if (_rc901aAdapter is not null)
        {
            _rc901aAdapter.StatusChanged -= OnRc901aStatusChanged;
            _rc901aAdapter = null;
        }
        _runtime?.Dispose();
        _runtime = null;
        _settingsWriteGate.Dispose();
        _gate.Dispose();
        _cancellation.Dispose();
    }
}
