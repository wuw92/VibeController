namespace VibeController.Core.Execution;

public interface IForegroundAppService
{
    string? GetForegroundProcess();
    bool TryActivate(string processName);
    IReadOnlyList<string> GetRunningProcesses() => [];
}
