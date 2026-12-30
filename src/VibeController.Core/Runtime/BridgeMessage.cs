using System.Text.Json;
using System.Text.Json.Serialization;
using VibeController.Core.Devices;
using VibeController.Core.Domain;

namespace VibeController.Core.Runtime;

public sealed record BridgeMessage<T>(int Version, string Type, T Payload);

public sealed record CommandResultPayload(string RequestId, bool Succeeded,
    RuntimeConfigurationPayload Configuration, string? Error = null);

public sealed record SettingsPersistencePayload(string? Error);

public sealed record ShortcutCapturePayload(string Status, string? Shortcut = null);

public sealed record RuntimeStatePayload(
    string ConnectionState,
    int ControllerIndex,
    bool MappingEnabled,
    bool TestMode,
    uint PacketNumber,
    IReadOnlyDictionary<string, float> Controls,
    string? LastAction,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    RuntimeConfigurationPayload? Configuration = null,
    RecentActionPayload? RecentAction = null);

public sealed record RecentActionPayload(string Control, string? Action, string Status,
    string? Message, AgentTarget Agent, ControllerType ControllerType);

public sealed record RuntimeConfigurationPayload(
    ControllerType ControllerType,
    int ActiveControllerIndex,
    bool CodexOnly,
    string DictationShortcut,
    float MouseSpeed,
    float ScrollSpeed,
    float DeadZone,
    bool StartWithWindows,
    IReadOnlyDictionary<string, string> Mappings,
    bool CodexLightbarEnabled = false,
    MicrophoneStatus? Microphone = null,
    CodexHookRegistrationStatus? CodexHook = null,
    CodexActivityStatus? CodexActivity = null,
    Rc901aStatus? Rc901a = null,
    Rc901aInputStatus? Rc901aInput = null,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? AgentMappings = null,
    AgentTarget ActiveAgent = AgentTarget.Codex,
    IReadOnlyDictionary<string, IReadOnlyList<AgentShortcutOption>>? AgentShortcuts = null,
    long Revision = 0,
    AgentTarget? ForegroundAgent = null);

public sealed record AgentShortcutOption(
    string Value,
    string Label,
    string? Shortcut,
    string Source,
    string? Message = null);

public sealed record Rc901aInputStatus(
    IReadOnlyList<Rc901aInputBinding> Bindings,
    Rc901aUnknownInputSignal? LastUnknown,
    Rc901aLearningStatus Learning);

public static class BridgeMessageFactory
{
    public static BridgeMessage<RuntimeStatePayload> RuntimeState(
        RuntimeState state,
        string? lastAction,
        RuntimeConfigurationPayload? configuration = null,
        RecentActionPayload? recentAction = null)
    {
        var controls = state.Snapshot.Controls.ToDictionary(
            control => CamelCase(control.ToString()),
            state.Snapshot.GetValue);
        var connectionState = CamelCase(state.ConnectionState.ToString());

        return new BridgeMessage<RuntimeStatePayload>(
            1,
            "runtimeState",
            new RuntimeStatePayload(
                connectionState,
                state.ControllerIndex,
                state.MappingEnabled,
                state.TestMode,
                state.PacketNumber,
                controls,
                lastAction,
                configuration,
                recentAction));
    }

    private static string CamelCase(string value) =>
        value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];
}

public static class BridgeJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static string Serialize<T>(T message) =>
        JsonSerializer.Serialize(message, Options);
}
