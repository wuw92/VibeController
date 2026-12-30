using System.ComponentModel;
using System.Runtime.InteropServices;

namespace VibeController.Infrastructure.Windows;

public sealed class WindowsShortcutCaptureHook : IShortcutCaptureHook
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private const uint LlkhfInjected = 0x00000010;

    private readonly Action<Action> _invokeOnMessageLoop;
    private readonly Action<Action> _postNotification;
    private readonly ShortcutCaptureProcessor _processor = new();
    private readonly LowLevelKeyboardProc _hookProc;
    private IntPtr _hookHandle;
    private bool _disposed;

    public WindowsShortcutCaptureHook(
        Action<Action> invokeOnMessageLoop,
        Action<Action>? postNotification = null)
    {
        _invokeOnMessageLoop = invokeOnMessageLoop;
        _postNotification = postNotification ?? invokeOnMessageLoop;
        _hookProc = OnKeyboardHook;
    }

    public event Action<string>? ShortcutCaptured;

    public event Action<string>? CapturePreview;

    public event Action? CaptureCancelled;

    public bool IsCapturing => Volatile.Read(ref _hookHandle) != IntPtr.Zero;

    public void Start()
    {
        _invokeOnMessageLoop(StartCore);
    }

    public void Stop()
    {
        _invokeOnMessageLoop(StopCore);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            _invokeOnMessageLoop(StopCore);
        }
        catch
        {
            StopCore();
        }
    }

    private void StartCore()
    {
        if (_disposed) return;
        // Reinstall so our WH_KEYBOARD_LL hook sits at the top of the LIFO chain
        // ahead of any already-running background hotkey tools.
        StopCore();
        _processor.Reset();
        var moduleHandle = GetModuleHandle(null);
        var handle = SetWindowsHookEx(WhKeyboardLl, _hookProc, moduleHandle, 0);
        if (handle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法安装低级键盘录制钩子");
        }

        Volatile.Write(ref _hookHandle, handle);
    }

    private void StopCore()
    {
        var handle = Interlocked.Exchange(ref _hookHandle, IntPtr.Zero);
        _processor.Reset();
        if (handle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(handle);
        }
    }

    private IntPtr OnKeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        var handle = Volatile.Read(ref _hookHandle);
        if (nCode < 0 || handle == IntPtr.Zero)
        {
            return CallNextHookEx(handle, nCode, wParam, lParam);
        }

        var message = wParam.ToInt32();
        var isKeyDown = message is WmKeyDown or WmSysKeyDown;
        var isKeyUp = message is WmKeyUp or WmSysKeyUp;
        if (!isKeyDown && !isKeyUp)
        {
            return CallNextHookEx(handle, nCode, wParam, lParam);
        }

        var info = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
        var isInjected = (info.Flags & LlkhfInjected) != 0;
        var decision = _processor.Process(info.VkCode, isKeyDown, isInjected);

        if (decision.CapturedShortcut is { } shortcut)
        {
            StopCore();
            _postNotification(() => ShortcutCaptured?.Invoke(shortcut));
        }
        else if (decision.Cancelled)
        {
            StopCore();
            _postNotification(() => CaptureCancelled?.Invoke());
        }
        else if (decision.Preview is { } preview)
        {
            _postNotification(() => CapturePreview?.Invoke(preview));
        }

        return decision.Swallow
            ? (IntPtr)1
            : CallNextHookEx(handle, nCode, wParam, lParam);
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct
    {
        public uint VkCode;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelKeyboardProc lpfn,
        IntPtr hMod,
        uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hhk,
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
