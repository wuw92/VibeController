using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using VibeController.Core.Devices;
using VibeController.Core.Domain;
using VibeController.Core.Mapping;

namespace VibeController.Infrastructure.Settings;

public sealed class JsonSettingsStore : ISettingsStore
{
    private const string FileName = "settings.json";
    private readonly string _directory;
    private readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public JsonSettingsStore(string directory)
    {
        _directory = directory;
    }

    private string SettingsPath => Path.Combine(_directory, FileName);

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(SettingsPath))
        {
            return AppSettings.CreateDefault();
        }

        try
        {
            await using var stream = File.OpenRead(SettingsPath);
            var root = await JsonNode.ParseAsync(stream, new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                cancellationToken: cancellationToken) as JsonObject
                ?? throw new JsonException("配置必须是对象");
            var legacy = !root.ContainsKey("overrides");
            var profile = root["profile"];
            if (legacy) root.Remove("profile");
            var settings = root.Deserialize<AppSettings>(_options) ?? throw new JsonException();
            if (legacy)
                settings = Migrate(settings, profile, root);
            else if (settings.Overrides is null || settings.Profile?.Mappings is null)
                throw new JsonException("缺少映射配置");
            else
                settings = settings with { Overrides = settings.Overrides.WithComparers(StringComparer.OrdinalIgnoreCase) };
            return settings with { Rc901aLearnedBindings = Rc901aInputBindings.NormalizeLearned(settings.Rc901aLearnedBindings) };
        }
        catch (JsonException)
        {
            var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmssfff");
            var corruptPath = Path.Combine(_directory, $"settings.corrupt-{timestamp}.json");
            File.Move(SettingsPath, corruptPath);
            return AppSettings.CreateDefault();
        }
    }

    private AppSettings Migrate(AppSettings settings, JsonNode? profile, JsonObject root)
    {
        var voice = root["dictationShortcut"]?.Deserialize<KeyboardShortcut>(_options);
        var guarded = root["codexOnly"]?.Deserialize<bool>() == true;
        var global = new Dictionary<ControllerControl, MappedAction>();
        var codex = new Dictionary<ControllerControl, MappedAction>();
        var deepSeek = new Dictionary<ControllerControl, MappedAction>();
        Read(profile, codex, primary: true);
        Read(root["deepSeekHarnessProfile"], deepSeek, primary: false);
        return settings.WithMappings(null, global)
            .WithMappings("chatgpt", codex)
            .WithMappings("deepseek harness", deepSeek);

        void Read(JsonNode? source, Dictionary<ControllerControl, MappedAction> local, bool primary)
        {
            if (source is not JsonObject obj || obj["mappings"] is not JsonObject mappings) return;
            foreach (var (name, node) in mappings)
            {
                if (node is not JsonObject entry || !Enum.TryParse<ControllerControl>(name, true, out var key) ||
                    !Enum.IsDefined(key)) continue;
                var kind = entry["kind"]?.ToString();
                MappedAction action;
                if (kind == "KeyboardShortcut" && entry["shortcut"]?.Deserialize<KeyboardShortcut>(_options) is { Key.Length: > 0 } shortcut)
                    action = new(MappedActionKind.KeyboardShortcut, shortcut);
                else if (kind == "CodexDictation")
                    action = voice is { Key.Length: > 0 } ? new(MappedActionKind.KeyboardShortcut, voice)
                        : settings.Profile.Mappings[ControllerControl.X];
                else if (Enum.TryParse<MappedActionKind>(kind, out var primitive) && Enum.IsDefined(primitive)
                    && primitive is not (MappedActionKind.KeyboardShortcut or MappedActionKind.ActivateWindow))
                    action = new(primitive);
                else if (!MappedActionCodec.TryParse(LegacyBinding(kind, entry["commandId"]?.ToString()), out action))
                    continue;

                var target = primary && (!guarded || kind is "CodexDictation" or "ActivateCodex" or "ActivateDeepSeekHarness")
                    ? global : local;
                target[key] = action;
            }
        }
    }

    private static string? LegacyBinding(string? kind, string? command) => kind switch
    {
        "ActivateCodex" => "activate:chatgpt",
        "ActivateDeepSeekHarness" => "activate:deepseek harness",
        "Send" => "shortcut:Enter",
        "Cancel" => "shortcut:Escape",
        "CommandPalette" => "shortcut:Ctrl+K",
        "PreviousChat" => "shortcut:Ctrl+Shift+[",
        "NextChat" => "shortcut:Ctrl+Shift+]",
        "PreviousRecentThread" or "PreviousTab" => "shortcut:Ctrl+Shift+Tab",
        "NextRecentThread" or "NextTab" => "shortcut:Ctrl+Tab",
        "DeepSeekCommand" => command switch
        {
            "fixed.send" => "shortcut:Enter",
            "session.new" => "shortcut:Ctrl+N",
            "session.search" => "shortcut:Ctrl+K",
            "settings.open" => "shortcut:Ctrl+,",
            "shortcuts.open" => "shortcut:Ctrl+/",
            "sidebar.left.toggle" => "shortcut:Ctrl+B",
            "sidebar.right.toggle" => "shortcut:Ctrl+Alt+B",
            "workspace.files" => "shortcut:Ctrl+P",
            "terminal.new" => "shortcut:Ctrl+`",
            "browser.new" => "shortcut:Ctrl+T",
            "workspace.add" => "shortcut:Ctrl+O",
            "workspace.openLocal" => "shortcut:Ctrl+Alt+O",
            "session.rename" => "shortcut:Ctrl+Alt+G",
            "session.fork" => "shortcut:Ctrl+Alt+F",
            "session.archive" => "shortcut:Ctrl+Shift+A",
            "pane.split" => "shortcut:Ctrl+\\",
            "pane.fullscreen.toggle" => "shortcut:Ctrl+Alt+Enter",
            "page.close" => "shortcut:Ctrl+W",
            "page.refresh" => "shortcut:Ctrl+R",
            _ => null,
        },
        _ => null,
    };

    public async Task SaveAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_directory);
        var temporaryPath = Path.Combine(_directory, $".{FileName}.{Guid.NewGuid():N}.tmp");
        var persistedSettings = settings with
        {
            Rc901aLearnedBindings = Rc901aInputBindings.NormalizeLearned(
                settings.Rc901aLearnedBindings),
        };

        try
        {
            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    persistedSettings,
                    _options,
                    cancellationToken);
            }

            File.Move(temporaryPath, SettingsPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
