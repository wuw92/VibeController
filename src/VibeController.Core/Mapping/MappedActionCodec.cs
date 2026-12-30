using VibeController.Core.Domain;

namespace VibeController.Core.Mapping;

public static class MappedActionCodec
{
    public static bool TryParse(string? name, out MappedAction action)
    {
        if (name?.StartsWith("activate:", StringComparison.Ordinal) == true)
        {
            var process = NormalizeProcess(name[9..]);
            action = new(MappedActionKind.ActivateWindow, ProcessName: process);
            return process is not null;
        }
        if (name?.StartsWith("shortcut:", StringComparison.Ordinal) == true)
        {
            var shortcut = ParseShortcut(name[9..]);
            action = new MappedAction(MappedActionKind.KeyboardShortcut, shortcut);
            return !string.IsNullOrWhiteSpace(shortcut.Key);
        }

        var kind = name switch
        {
            "mouseMove" => MappedActionKind.MouseMove,
            "mouseLeftClick" => MappedActionKind.MouseLeftClick,
            "mouseRightClick" => MappedActionKind.MouseRightClick,
            "mouseScroll" => MappedActionKind.MouseScroll,
            "mouseScrollUp" => MappedActionKind.MouseScrollUp,
            "mouseScrollDown" => MappedActionKind.MouseScrollDown,
            "none" => MappedActionKind.None,
            _ => (MappedActionKind?)null,
        };
        action = new MappedAction(kind ?? MappedActionKind.None);
        return kind is not null;
    }

    public static string Format(MappedAction action) => action.Kind switch
    {
        MappedActionKind.ActivateWindow => $"activate:{action.ProcessName}",
        MappedActionKind.KeyboardShortcut =>
            $"shortcut:{FormatShortcut(action.Shortcut ?? new KeyboardShortcut())}",
        MappedActionKind.MouseMove => "mouseMove",
        MappedActionKind.MouseLeftClick => "mouseLeftClick",
        MappedActionKind.MouseRightClick => "mouseRightClick",
        MappedActionKind.MouseScroll => "mouseScroll",
        MappedActionKind.MouseScrollUp => "mouseScrollUp",
        MappedActionKind.MouseScrollDown => "mouseScrollDown",
        _ => "none",
    };

    public static string? NormalizeProcess(string name)
    {
        var process = name.Trim().ToLowerInvariant();
        if (process.EndsWith(".exe", StringComparison.Ordinal)) process = process[..^4].TrimEnd();
        return process is "" or "." or ".." || process.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            ? null : process;
    }

    private static KeyboardShortcut ParseShortcut(string text)
    {
        var parts = text.Split(
            '+',
            StringSplitOptions.TrimEntries);
        var modifiers = parts[..^1]
            .Select(part => part.ToLowerInvariant() switch
            {
                "ctrl" or "control" => (KeyModifier?)KeyModifier.Control,
                "shift" => KeyModifier.Shift,
                "alt" => KeyModifier.Alt,
                "win" or "windows" or "meta" => KeyModifier.Windows,
                _ => null,
            })
            .ToArray();
        if (modifiers.Any(modifier => modifier is null)) return new KeyboardShortcut();
        return new KeyboardShortcut(parts[^1], modifiers.Select(modifier => modifier!.Value).Distinct());
    }

    private static string FormatShortcut(KeyboardShortcut shortcut) => string.Join(
        "+",
        shortcut.Modifiers.Select(modifier => modifier switch
        {
            KeyModifier.Control => "Ctrl",
            KeyModifier.Shift => "Shift",
            KeyModifier.Alt => "Alt",
            KeyModifier.Windows => "Win",
            _ => modifier.ToString(),
        }).Append(shortcut.Key));
}
