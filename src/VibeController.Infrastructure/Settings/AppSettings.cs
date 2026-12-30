using System.Collections.Immutable;
using VibeController.Core.Devices;
using VibeController.Core.Domain;
using VibeController.Core.Mapping;

namespace VibeController.Infrastructure.Settings;

public sealed record AppSettings
{
    public ControllerType ControllerType { get; init; } = ControllerType.Xbox;

    public int ActiveControllerIndex { get; init; }

    public bool MappingEnabled { get; init; }

    public float MouseSpeed { get; init; }

    public float ScrollSpeed { get; init; }

    public float DeadZone { get; init; }

    public int RepeatDelayMilliseconds { get; init; }

    public int RepeatIntervalMilliseconds { get; init; }

    public bool StartWithWindows { get; init; }

    public bool CodexLightbarEnabled { get; init; }

    public MappingProfile Profile { get; init; } = DefaultProfileFactory.Create();

    public ImmutableDictionary<string, ImmutableDictionary<ControllerControl, MappedAction>> Overrides { get; init; }
        = ImmutableDictionary.Create<string, ImmutableDictionary<ControllerControl, MappedAction>>(StringComparer.OrdinalIgnoreCase);

    public AppSettings WithMappings(string? app, IReadOnlyDictionary<ControllerControl, MappedAction> changes)
    {
        var profile = app is null ? Profile.WithMappings(changes) : Profile;
        var overrides = Overrides;
        if (app is not null)
        {
            var current = overrides.GetValueOrDefault(app) ?? ImmutableDictionary<ControllerControl, MappedAction>.Empty;
            overrides = overrides.SetItem(app, current.SetItems(changes));
        }
        foreach (var (name, bindings) in overrides)
        {
            var diff = bindings.RemoveRange(bindings.Keys.Where(key =>
                profile.TryGetAction(key, out var inherited) &&
                SameBinding(inherited, bindings[key])));
            overrides = diff.IsEmpty ? overrides.Remove(name) : overrides.SetItem(name, diff);
        }
        return this with { Profile = profile, Overrides = overrides };
    }

    private static bool SameBinding(MappedAction left, MappedAction right) =>
        left.Kind == right.Kind && left.ProcessName == right.ProcessName &&
        (left.Shortcut == right.Shortcut ||
         left.Shortcut is { } a && right.Shortcut is { } b &&
         string.Equals(a.Key, b.Key, StringComparison.OrdinalIgnoreCase) && a.SecondKey == b.SecondKey &&
         a.Modifiers.Order().SequenceEqual(b.Modifiers.Order()));

    public IReadOnlyList<Rc901aInputBinding> Rc901aLearnedBindings { get; init; } = [];

    public static AppSettings CreateDefault() => new()
    {
        ControllerType = ControllerType.Xbox,
        ActiveControllerIndex = 0,
        MappingEnabled = true,
        MouseSpeed = 14f,
        ScrollSpeed = 8f,
        DeadZone = 0.12f,
        RepeatDelayMilliseconds = 350,
        RepeatIntervalMilliseconds = 90,
        StartWithWindows = false,
        CodexLightbarEnabled = false,
    };
}
