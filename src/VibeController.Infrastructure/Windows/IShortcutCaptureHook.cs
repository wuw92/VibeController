namespace VibeController.Infrastructure.Windows;

public interface IShortcutCaptureHook : IDisposable
{
    event Action<string>? ShortcutCaptured;

    event Action? CaptureCancelled;

    bool IsCapturing { get; }

    void Start();

    void Stop();
}
