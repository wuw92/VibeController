namespace VibeController.Infrastructure.Windows;

public readonly record struct ShortcutCaptureDecision(
    bool Swallow,
    string? CapturedShortcut = null,
    bool Cancelled = false,
    string? Preview = null);

public sealed class ShortcutCaptureProcessor
{
    private const uint VkBackspace = 0x08;
    private const uint VkTab = 0x09;
    private const uint VkEnter = 0x0D;
    private const uint VkShift = 0x10;
    private const uint VkControl = 0x11;
    private const uint VkAlt = 0x12;
    private const uint VkEscape = 0x1B;
    private const uint VkSpace = 0x20;
    private const uint VkPageUp = 0x21;
    private const uint VkPageDown = 0x22;
    private const uint VkEnd = 0x23;
    private const uint VkHome = 0x24;
    private const uint VkLeft = 0x25;
    private const uint VkUp = 0x26;
    private const uint VkRight = 0x27;
    private const uint VkDown = 0x28;
    private const uint VkInsert = 0x2D;
    private const uint VkDelete = 0x2E;
    private const uint VkLWin = 0x5B;
    private const uint VkRWin = 0x5C;
    private const uint VkF1 = 0x70;
    private const uint VkF24 = 0x87;
    private const uint VkLShift = 0xA0;
    private const uint VkRShift = 0xA1;
    private const uint VkLControl = 0xA2;
    private const uint VkRControl = 0xA3;
    private const uint VkLAlt = 0xA4;
    private const uint VkRAlt = 0xA5;
    private const uint VkOemSemicolon = 0xBA;
    private const uint VkOemPlus = 0xBB;
    private const uint VkOemComma = 0xBC;
    private const uint VkOemMinus = 0xBD;
    private const uint VkOemPeriod = 0xBE;
    private const uint VkOemQuestion = 0xBF;
    private const uint VkOemTilde = 0xC0;
    private const uint VkOemOpenBrackets = 0xDB;
    private const uint VkOemPipe = 0xDC;
    private const uint VkOemCloseBrackets = 0xDD;
    private const uint VkOemQuotes = 0xDE;

    private readonly HashSet<uint> _pressedModifiers = [];

    public void Reset() => _pressedModifiers.Clear();

    public ShortcutCaptureDecision Process(uint vkCode, bool isKeyDown, bool isInjected)
    {
        if (isInjected)
        {
            return new ShortcutCaptureDecision(Swallow: false);
        }

        if (IsModifier(vkCode))
        {
            var changed = isKeyDown
                ? _pressedModifiers.Add(vkCode)
                : _pressedModifiers.Remove(vkCode);

            return new ShortcutCaptureDecision(
                Swallow: true,
                Preview: changed ? FormatModifierPreview() : null);
        }

        if (!isKeyDown)
        {
            return new ShortcutCaptureDecision(Swallow: true);
        }

        if (vkCode == VkEscape && _pressedModifiers.Count == 0)
        {
            _pressedModifiers.Clear();
            return new ShortcutCaptureDecision(Swallow: true, Cancelled: true);
        }

        var keyName = MapKeyName(vkCode);
        if (keyName is null)
        {
            return new ShortcutCaptureDecision(Swallow: true);
        }

        var parts = new List<string>(5);
        if (HasControl()) parts.Add("Ctrl");
        if (HasShift()) parts.Add("Shift");
        if (HasAlt()) parts.Add("Alt");
        if (HasWin()) parts.Add("Win");
        parts.Add(keyName);

        _pressedModifiers.Clear();
        return new ShortcutCaptureDecision(Swallow: true, CapturedShortcut: string.Join("+", parts));
    }

    private string FormatModifierPreview()
    {
        var parts = new List<string>(4);
        if (HasControl()) parts.Add("Ctrl");
        if (HasShift()) parts.Add("Shift");
        if (HasAlt()) parts.Add("Alt");
        if (HasWin()) parts.Add("Win");
        return parts.Count == 0 ? string.Empty : $"{string.Join(" + ", parts)} + ...";
    }

    private bool HasControl() =>
        _pressedModifiers.Contains(VkControl) ||
        _pressedModifiers.Contains(VkLControl) ||
        _pressedModifiers.Contains(VkRControl);

    private bool HasShift() =>
        _pressedModifiers.Contains(VkShift) ||
        _pressedModifiers.Contains(VkLShift) ||
        _pressedModifiers.Contains(VkRShift);

    private bool HasAlt() =>
        _pressedModifiers.Contains(VkAlt) ||
        _pressedModifiers.Contains(VkLAlt) ||
        _pressedModifiers.Contains(VkRAlt);

    private bool HasWin() =>
        _pressedModifiers.Contains(VkLWin) ||
        _pressedModifiers.Contains(VkRWin);

    private static bool IsModifier(uint vkCode) => vkCode is
        VkShift or VkLShift or VkRShift or
        VkControl or VkLControl or VkRControl or
        VkAlt or VkLAlt or VkRAlt or
        VkLWin or VkRWin;

    private static string? MapKeyName(uint vkCode)
    {
        if (vkCode is >= 0x41 and <= 0x5A)
        {
            return ((char)vkCode).ToString();
        }

        if (vkCode is >= 0x30 and <= 0x39)
        {
            return ((char)vkCode).ToString();
        }

        if (vkCode is >= VkF1 and <= VkF24)
        {
            return $"F{vkCode - VkF1 + 1}";
        }

        return vkCode switch
        {
            VkBackspace => "Backspace",
            VkTab => "Tab",
            VkEnter => "Enter",
            VkEscape => "Escape",
            VkSpace => "Space",
            VkPageUp => "PageUp",
            VkPageDown => "PageDown",
            VkEnd => "End",
            VkHome => "Home",
            VkLeft => "ArrowLeft",
            VkUp => "ArrowUp",
            VkRight => "ArrowRight",
            VkDown => "ArrowDown",
            VkInsert => "Insert",
            VkDelete => "Delete",
            VkOemSemicolon => ";",
            VkOemPlus => "Plus",
            VkOemComma => ",",
            VkOemMinus => "-",
            VkOemPeriod => ".",
            VkOemQuestion => "/",
            VkOemTilde => "`",
            VkOemOpenBrackets => "[",
            VkOemPipe => "\\",
            VkOemCloseBrackets => "]",
            VkOemQuotes => "'",
            _ => null,
        };
    }
}
