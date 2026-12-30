using VibeController.Core.Domain;
using VibeController.Core.Execution;
using VibeController.Core.Mapping;

namespace VibeController.Core.Tests.Execution;

public sealed class ActionDispatcherTests
{
    private static readonly ActionExecutionOptions Options = new(14, 8);

    [Fact]
    public async Task Dispatch_ForwardsTheInvocation()
    {
        var executor = new FakeActionExecutor();
        var dispatcher = new ActionDispatcher(executor);

        var invocation = Invocation(MappedActionKind.MouseLeftClick);
        var result = await dispatcher.DispatchAsync(invocation, Options);

        Assert.Equal(ActionDispatchStatus.Dispatched, result.Status);
        Assert.Equal(invocation, Assert.Single(executor.Invocations));
    }

    [Fact]
    public async Task Dispatch_ReturnsFailureWhenWindowsRejectsInput()
    {
        var dispatcher = new ActionDispatcher(
            new ThrowingActionExecutor());

        var result = await dispatcher.DispatchAsync(Invocation(MappedActionKind.MouseLeftClick), Options);

        Assert.Equal(ActionDispatchStatus.Failed, result.Status);
        Assert.Contains("输入未发送", result.Message);
    }

    private static ActionInvocation Invocation(MappedActionKind kind) => new(
        new MappedAction(kind),
        new InputEvent(
            ControllerControl.X,
            InputEdge.Pressed,
            1f,
            DateTimeOffset.Parse("2026-07-18T00:00:00Z")));

    private sealed class FakeActionExecutor : IActionExecutor
    {
        public List<ActionInvocation> Invocations { get; } = [];

        public Task ExecuteAsync(
            ActionInvocation invocation,
            ActionExecutionOptions options,
            CancellationToken cancellationToken = default)
        {
            Invocations.Add(invocation);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingActionExecutor : IActionExecutor
    {
        public Task ExecuteAsync(ActionInvocation invocation, ActionExecutionOptions options, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("native failure");
    }
}
