using System.Collections.Immutable;
using VibeController.Core.Domain;

namespace VibeController.Core.Mapping;

public static class DefaultProfileFactory
{
    public static MappingProfile Create()
    {
        var voice = new MappedAction(MappedActionKind.KeyboardShortcut,
            new KeyboardShortcut("F12", [KeyModifier.Control, KeyModifier.Alt, KeyModifier.Shift]));
        var mappings = new Dictionary<ControllerControl, MappedAction>
        {
            [ControllerControl.X] = voice,
            [ControllerControl.A] = Shortcut("Enter"),
            [ControllerControl.B] = Shortcut("Backspace"),
            [ControllerControl.DPadUp] = Shortcut("ArrowUp"),
            [ControllerControl.DPadDown] = Shortcut("ArrowDown"),
            [ControllerControl.DPadLeft] = Shortcut("ArrowLeft"),
            [ControllerControl.DPadRight] = Shortcut("ArrowRight"),
            [ControllerControl.LeftStickX] = new(MappedActionKind.MouseMove),
            [ControllerControl.LeftStickY] = new(MappedActionKind.MouseMove),
            [ControllerControl.RightTrigger] = new(MappedActionKind.MouseLeftClick),
            [ControllerControl.LeftTrigger] = new(MappedActionKind.MouseRightClick),
            [ControllerControl.RightStickLeft] = Shortcut("ArrowLeft"),
            [ControllerControl.RightStickRight] = Shortcut("ArrowRight"),
            [ControllerControl.RightStickUp] = Shortcut("ArrowUp"),
            [ControllerControl.RightStickDown] = Shortcut("ArrowDown"),
            [ControllerControl.TouchpadX] = new(MappedActionKind.MouseMove),
            [ControllerControl.TouchpadY] = new(MappedActionKind.MouseMove),
            [ControllerControl.TouchpadButton] = new(MappedActionKind.MouseLeftClick),
            [ControllerControl.RemoteUp] = Shortcut("ArrowUp"),
            [ControllerControl.RemoteDown] = Shortcut("ArrowDown"),
            [ControllerControl.RemoteLeft] = Shortcut("ArrowLeft"),
            [ControllerControl.RemoteRight] = Shortcut("ArrowRight"),
            [ControllerControl.RemoteOk] = Shortcut("Enter"),
            [ControllerControl.RemoteBack] = Shortcut("Backspace"),
            [ControllerControl.RemoteMic] = voice,
        };

        foreach (var control in Enum.GetValues<ControllerControl>())
            mappings.TryAdd(control, new(MappedActionKind.None));

        return new MappingProfile(mappings.ToImmutableDictionary());
    }

    private static MappedAction Shortcut(string key) =>
        new(MappedActionKind.KeyboardShortcut, new KeyboardShortcut(key));
}
