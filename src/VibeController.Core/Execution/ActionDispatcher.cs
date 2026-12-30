using VibeController.Core.Mapping;

namespace VibeController.Core.Execution;

public enum ActionDispatchStatus
{
    Dispatched,
    Failed,
}

public sealed record ActionDispatchResult(ActionDispatchStatus Status, string Message, ActionInvocation? Invocation = null);

public sealed class ActionDispatcher(IActionExecutor executor)
{
    public async Task<ActionDispatchResult> DispatchAsync(
        ActionInvocation invocation,
        ActionExecutionOptions options,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await executor.ExecuteAsync(invocation, options, cancellationToken);
            return new ActionDispatchResult(
                ActionDispatchStatus.Dispatched,
                "输入已发出", invocation);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new ActionDispatchResult(
                ActionDispatchStatus.Failed,
                $"输入未发送：{exception.Message}", invocation);
        }
    }
}
