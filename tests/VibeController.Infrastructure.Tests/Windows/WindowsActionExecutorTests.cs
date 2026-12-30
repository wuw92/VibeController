using VibeController.Core.Domain;
using VibeController.Core.Execution;
using VibeController.Core.Mapping;
using VibeController.Infrastructure.Windows;

namespace VibeController.Infrastructure.Tests.Windows;

public sealed class WindowsActionExecutorTests
{
    private static readonly ActionExecutionOptions Options = new(14, 8);

    [Fact]
    public async Task Execute_ActivatesNamedWindowOrReportsFailureWithoutSendingKeys()
    {
        var input = new FakeWindowsInputApi();
        var executor = new WindowsActionExecutor(input, new Windows());
        await executor.ExecuteAsync(Invocation(new(MappedActionKind.ActivateWindow, ProcessName: "editor")), Options);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            executor.ExecuteAsync(Invocation(new(MappedActionKind.ActivateWindow, ProcessName: "missing")), Options));
        Assert.Empty(input.KeyboardSequences);
    }

    [Fact]
    public async Task Execute_SendsRecordedKeys()
    {
        var input = new FakeWindowsInputApi();
        var executor = new WindowsActionExecutor(input, new Windows());
        await executor.ExecuteAsync(Invocation(new(MappedActionKind.KeyboardShortcut, new("K", [KeyModifier.Control]))), Options);
        AssertShortcut(Assert.Single(input.KeyboardSequences), VirtualKey.Control, VirtualKey.K);
    }

    [Theory]
    [InlineData(MappedActionKind.MouseScrollUp, 120)]
    [InlineData(MappedActionKind.MouseScrollDown, -120)]
    public async Task Execute_DirectionalScrollUsesExplicitWheelDirection(
        MappedActionKind kind,
        int expectedDelta)
    {
        var input = new FakeWindowsInputApi();
        var executor = new WindowsActionExecutor(input, new Windows());

        await executor.ExecuteAsync(Invocation(new MappedAction(kind)), Options);

        Assert.Equal(expectedDelta, Assert.Single(input.ScrollDeltas));
    }

    [Theory]
    [InlineData(ControllerControl.LeftStickX, 0.5f, 7, 0)]
    [InlineData(ControllerControl.LeftStickY, 0.5f, 0, -7)]
    [InlineData(ControllerControl.TouchpadX, 0.5f, 7, 0)]
    [InlineData(ControllerControl.TouchpadY, 0.5f, 0, 7)]
    public async Task Execute_MouseMoveUsesControlAxisAndConfiguredSpeed(
        ControllerControl control,
        float value,
        int expectedX,
        int expectedY)
    {
        var input = new FakeWindowsInputApi();
        var executor = new WindowsActionExecutor(input, new Windows());

        await executor.ExecuteAsync(
            Invocation(
                new MappedAction(MappedActionKind.MouseMove),
                control,
                InputEdge.Changed,
                value),
            Options);

        Assert.Equal((expectedX, expectedY), Assert.Single(input.MouseMoves));
    }

    private static ActionInvocation Invocation(
        MappedAction action,
        ControllerControl control = ControllerControl.X,
        InputEdge edge = InputEdge.Pressed,
        float value = 1f) => new(
        action,
        new InputEvent(control, edge, value, DateTimeOffset.UnixEpoch));

    private static void AssertShortcut(
        IReadOnlyList<KeyboardInputStroke> strokes,
        params VirtualKey[] keys)
    {
        Assert.Equal(keys.Length * 2, strokes.Count);
        for (var index = 0; index < keys.Length; index++)
        {
            Assert.Equal(new KeyboardInputStroke(keys[index], KeyDirection.Down), strokes[index]);
            Assert.Equal(
                new KeyboardInputStroke(keys[^(index + 1)], KeyDirection.Up),
                strokes[keys.Length + index]);
        }
    }

    private sealed class FakeWindowsInputApi : IWindowsInputApi
    {
        public List<IReadOnlyList<KeyboardInputStroke>> KeyboardSequences { get; } = [];

        public List<(int X, int Y)> MouseMoves { get; } = [];

        public List<int> ScrollDeltas { get; } = [];

        public void SendKeyboard(IReadOnlyList<KeyboardInputStroke> strokes) =>
            KeyboardSequences.Add(strokes);

        public void MoveMouse(int deltaX, int deltaY) => MouseMoves.Add((deltaX, deltaY));

        public void Click(MouseButton button)
        {
        }

        public void Scroll(int delta) => ScrollDeltas.Add(delta);
    }

    private sealed class Windows : IForegroundAppService
    {
        public string? GetForegroundProcess() => null;
        public bool TryActivate(string processName) => processName == "editor";
    }
}
