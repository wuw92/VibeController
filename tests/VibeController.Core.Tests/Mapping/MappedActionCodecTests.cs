using VibeController.Core.Domain;
using VibeController.Core.Mapping;

namespace VibeController.Core.Tests.Mapping;

public sealed class MappedActionCodecTests
{
    [Theory]
    [InlineData("activate:my editor", MappedActionKind.ActivateWindow)]
    [InlineData("mouseScroll", MappedActionKind.MouseScroll)]
    [InlineData("mouseMove", MappedActionKind.MouseMove)]
    [InlineData("mouseLeftClick", MappedActionKind.MouseLeftClick)]
    [InlineData("mouseRightClick", MappedActionKind.MouseRightClick)]
    [InlineData("mouseScrollUp", MappedActionKind.MouseScrollUp)]
    [InlineData("mouseScrollDown", MappedActionKind.MouseScrollDown)]
    [InlineData("none", MappedActionKind.None)]
    public void TryParse_AcceptsEveryExposedAction(
        string name,
        MappedActionKind expectedKind)
    {
        var parsed = MappedActionCodec.TryParse(name, out var action);

        Assert.True(parsed);
        Assert.Equal(expectedKind, action.Kind);
        Assert.Equal(name, MappedActionCodec.Format(action));
    }

    [Fact]
    public void TryParse_AcceptsCustomKeyboardShortcut()
    {
        var parsed = MappedActionCodec.TryParse(
            "shortcut:Ctrl+Shift+K",
            out var action);

        Assert.True(parsed);
        Assert.Equal(MappedActionKind.KeyboardShortcut, action.Kind);
        Assert.Equal("K", action.Shortcut?.Key);
        Assert.Equal(
            [KeyModifier.Control, KeyModifier.Shift],
            action.Shortcut?.Modifiers);
        Assert.Equal("shortcut:Ctrl+Shift+K", MappedActionCodec.Format(action));
    }

    [Theory]
    [InlineData("previousModel")]
    [InlineData("nextModel")]
    [InlineData("deepseek:session.search")]
    [InlineData("send")]
    [InlineData("shortcut:NotAModifier+K")]
    [InlineData("activate:")]
    [InlineData("activate:C:/app.exe")]
    public void TryParse_RejectsRemovedOrAmbiguousActions(string name)
    {
        Assert.False(MappedActionCodec.TryParse(name, out _));
    }
}
