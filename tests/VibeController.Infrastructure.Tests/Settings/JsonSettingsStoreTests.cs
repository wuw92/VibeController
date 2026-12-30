using System.Text.Json;
using VibeController.Core.Devices;
using VibeController.Core.Domain;
using VibeController.Core.Mapping;
using VibeController.Infrastructure.Settings;

namespace VibeController.Infrastructure.Tests.Settings;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "VibeController.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task SaveAndLoad_RoundTripsCustomMappingAndPreferences()
    {
        var profile = DefaultProfileFactory.Create().WithMapping(
            ControllerControl.View,
            new MappedAction(
                MappedActionKind.KeyboardShortcut,
                new KeyboardShortcut("K", [KeyModifier.Control, KeyModifier.Alt])));
        var expected = AppSettings.CreateDefault() with
        {
            ActiveControllerIndex = 2,
            MappingEnabled = false,
            CodexLightbarEnabled = false,
            MouseSpeed = 18f,
            Profile = profile,
        };
        var store = new JsonSettingsStore(_directory);

        await store.SaveAsync(expected);
        var actual = await store.LoadAsync();

        Assert.Equal(expected.ActiveControllerIndex, actual.ActiveControllerIndex);
        Assert.Equal(expected.MappingEnabled, actual.MappingEnabled);
        Assert.Equal(expected.CodexLightbarEnabled, actual.CodexLightbarEnabled);
        Assert.Equal(expected.MouseSpeed, actual.MouseSpeed);
        Assert.True(actual.Profile.TryGetAction(ControllerControl.View, out var action));
        Assert.Equal(MappedActionKind.KeyboardShortcut, action.Kind);
        Assert.Equal("K", action.Shortcut?.Key);
        Assert.Equal([KeyModifier.Control, KeyModifier.Alt], action.Shortcut?.Modifiers);
    }

    [Fact]
    public async Task SaveAndLoad_RoundTripsControllerType()
    {
        var store = new JsonSettingsStore(_directory);
        await store.SaveAsync(AppSettings.CreateDefault() with
        {
            ControllerType = ControllerType.PlayStation5,
        });

        var actual = await store.LoadAsync();

        Assert.Equal(ControllerType.PlayStation5, actual.ControllerType);
    }

    [Fact]
    public async Task Load_WhenFileIsMissing_ReturnsDefaults()
    {
        var store = new JsonSettingsStore(_directory);

        var settings = await store.LoadAsync();

        Assert.True(settings.MappingEnabled);
        Assert.False(settings.CodexLightbarEnabled);
        Assert.Empty(settings.Overrides);
        Assert.Equal("shortcut:Ctrl+Alt+Shift+F12", MappedActionCodec.Format(settings.Profile.Mappings[ControllerControl.X]));
        Assert.Empty(settings.Rc901aLearnedBindings);
    }

    [Fact]
    public async Task Load_ExistingJsonWithoutLearnedBindingsUsesAnEmptyList()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(
            Path.Combine(_directory, "settings.json"),
            """{"mappingEnabled":true}""");
        var store = new JsonSettingsStore(_directory);

        var settings = await store.LoadAsync();

        Assert.Empty(settings.Rc901aLearnedBindings);
    }

    [Fact]
    public async Task Load_LearnedBindingsWithNullElementIgnoresTheInvalidEntry()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(
            Path.Combine(_directory, "settings.json"),
            """
            {
              "rc901aLearnedBindings": [
                null,
                {
                  "kind": "ConsumerControl",
                  "code": 548,
                  "control": "RemoteBack",
                  "source": "Learned"
                }
              ]
            }
            """);
        var store = new JsonSettingsStore(_directory);

        var settings = await store.LoadAsync();

        Assert.Equal(
        [
            new(
                Rc901aRawInputKind.ConsumerControl,
                0x0224,
                ControllerControl.RemoteBack,
                Rc901aBindingSource.Learned),
        ],
            settings.Rc901aLearnedBindings);
    }

    [Fact]
    public async Task SaveAndLoad_RoundTripsOnlyNormalizedLearnedBindings()
    {
        var learned = new Rc901aInputBinding(
            Rc901aRawInputKind.ConsumerControl,
            0x0224,
            ControllerControl.RemoteBack,
            Rc901aBindingSource.Learned);
        var store = new JsonSettingsStore(_directory);
        await store.SaveAsync(AppSettings.CreateDefault() with
        {
            Rc901aLearnedBindings =
            [
                learned,
                new(
                    Rc901aRawInputKind.Keyboard,
                    0x26,
                    ControllerControl.RemoteMenu,
                    Rc901aBindingSource.Learned),
                new(
                    Rc901aRawInputKind.ConsumerControl,
                    0x00E9,
                    ControllerControl.RemoteVolumeUp,
                    Rc901aBindingSource.VerifiedDefault),
            ],
        });

        var actual = await store.LoadAsync();
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(
            Path.Combine(_directory, "settings.json")));

        Assert.Equal(
        [
            learned,
            new(
                Rc901aRawInputKind.Keyboard,
                0x26,
                ControllerControl.RemoteMenu,
                Rc901aBindingSource.Learned),
        ],
            actual.Rc901aLearnedBindings);
        var persisted = json.RootElement
            .GetProperty("rc901aLearnedBindings")
            .EnumerateArray()
            .ToArray();
        Assert.Equal(2, persisted.Length);
        Assert.All(
            persisted,
            binding => Assert.Equal(
                "Learned",
                binding.GetProperty("source").GetString()));
    }

    [Fact]
    public async Task Load_WhenFileIsMalformed_PreservesCorruptCopyAndReturnsDefaults()
    {
        Directory.CreateDirectory(_directory);
        var settingsPath = Path.Combine(_directory, "settings.json");
        await File.WriteAllTextAsync(settingsPath, "{ definitely-not-json }");
        var store = new JsonSettingsStore(_directory);

        var settings = await store.LoadAsync();

        Assert.True(settings.MappingEnabled);
        Assert.False(File.Exists(settingsPath));
        var corruptCopies = Directory.GetFiles(_directory, "settings.corrupt-*.json");
        Assert.Single(corruptCopies);
        Assert.Equal("{ definitely-not-json }", await File.ReadAllTextAsync(corruptCopies[0]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Load_MigratesOldProfilesToEditableBindingsAndRoundTripsSparseDifferences(bool guarded)
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        await File.WriteAllTextAsync(path, """
            {
              "codexOnly": GUARD, "mouseSpeed": 19, "codexLightbarEnabled": true,
              "dictationShortcut": {"key":"F8","modifiers":["Control"]},
              "profile":{"mappings":{
                "X":{"kind":"CodexDictation"}, "A":{"kind":"Send"}, "Y":{"kind":"KeyboardShortcut","shortcut":{"key":"F6"}},
                "Menu":{"kind":"ActivateCodex"}, "DPadLeft":{"kind":"DecreaseReasoning"}
              }},
              "deepSeekHarnessProfile":{"mappings":{
                "X":{"kind":"None"}, "A":{"kind":"DeepSeekCommand","commandId":"fixed.send"},
                "Y":{"kind":"DeepSeekCommand","commandId":"session.search"}
              }}
            }
            """.Replace("GUARD", JsonSerializer.Serialize(guarded)));
        var store = new JsonSettingsStore(_directory);
        var migrated = await store.LoadAsync();
        await store.SaveAsync(migrated);
        var settings = await store.LoadAsync();
        Assert.DoesNotContain("DeepSeekCommand", await File.ReadAllTextAsync(path));
        Assert.Equal(19, settings.MouseSpeed);
        Assert.True(settings.CodexLightbarEnabled);
        var mappings = settings.Profile.Mappings;
        Assert.Equal("shortcut:Ctrl+F8", MappedActionCodec.Format(mappings[ControllerControl.X]));
        Assert.Equal("chatgpt", mappings[ControllerControl.Menu].ProcessName);
        Assert.Equal("ArrowLeft", mappings[ControllerControl.DPadLeft].Shortcut?.Key);
        Assert.Equal(MappedActionKind.MouseMove, mappings[ControllerControl.TouchpadX].Kind);
        Assert.Equal("Enter", mappings[ControllerControl.RemoteOk].Shortcut?.Key);
        Assert.Equal("F6", (guarded ? settings.Overrides["CHATGPT"] : mappings)[ControllerControl.Y].Shortcut?.Key);
        if (guarded) Assert.Equal(MappedActionKind.None, mappings[ControllerControl.Y].Kind);
        var diff = settings.Overrides["DeepSeek Harness"];
        Assert.Equal(2, diff.Count);
        Assert.Equal(MappedActionKind.None, diff[ControllerControl.X].Kind);
        Assert.Equal("shortcut:Ctrl+K", MappedActionCodec.Format(diff[ControllerControl.Y]));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
