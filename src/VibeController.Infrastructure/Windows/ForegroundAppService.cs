using System.Diagnostics;
using System.Runtime.InteropServices;
using VibeController.Core.Execution;

namespace VibeController.Infrastructure.Windows;

public sealed class ForegroundAppService : IForegroundAppService
{
    private const int ShowRestore = 9;
    private IntPtr _cachedWindow;
    private uint _cachedProcessId;
    private string? _cachedProcessName;

    public string? GetForegroundProcess()
    {
        var window = GetForegroundWindow();
        if (window == IntPtr.Zero)
        {
            return null;
        }

        GetWindowThreadProcessId(window, out var processId);
        if (processId == 0)
        {
            return null;
        }

        if (window == _cachedWindow && processId == _cachedProcessId && _cachedProcessName is not null)
        {
            return _cachedProcessName;
        }

        try
        {
            using var process = Process.GetProcessById((int)processId);
            _cachedWindow = window;
            _cachedProcessId = processId;
            _cachedProcessName = process.ProcessName;
            return _cachedProcessName;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public bool TryActivate(string processName)
    {
        var processes = Process.GetProcessesByName(processName);
        try
        {
            foreach (var process in processes)
            {
                var window = process.MainWindowHandle;
                if (window == IntPtr.Zero) continue;
                ShowWindow(window, ShowRestore);
                return SetForegroundWindow(window);
            }
            return false;
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
    }

    public IReadOnlyList<string> GetRunningProcesses()
    {
        var currentPid = Environment.ProcessId;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == currentPid || process.MainWindowHandle == IntPtr.Zero)
                    {
                        continue;
                    }

                    var name = process.ProcessName.Trim().ToLowerInvariant();
                    if (name.Length > 0)
                    {
                        names.Add(name);
                    }
                }
                catch (System.ComponentModel.Win32Exception)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        return names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr window, int command);
}
