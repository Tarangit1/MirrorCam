using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace MirrorCam.Services;

public sealed class HotkeyManager
{
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_ID = 9000;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;

    private HwndSource? _source;
    private Action? _callback;
    private IntPtr _windowHandle;
    private bool _isRegistered;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public void Register(Window window, ModifierKeys modifiers, Key key, Action callback)
    {
        Unregister();

        _callback = callback;
        _windowHandle = new WindowInteropHelper(window).Handle;

        if (_windowHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Cannot register hotkey before the window handle is created.");
        }

        _source = HwndSource.FromHwnd(_windowHandle);
        _source?.AddHook(HwndHook);

        uint mod = 0;
        if (modifiers.HasFlag(ModifierKeys.Alt)) mod |= MOD_ALT;
        if (modifiers.HasFlag(ModifierKeys.Control)) mod |= MOD_CONTROL;
        if (modifiers.HasFlag(ModifierKeys.Shift)) mod |= MOD_SHIFT;
        if (modifiers.HasFlag(ModifierKeys.Windows)) mod |= MOD_WIN;
        mod |= MOD_NOREPEAT;

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        if (!RegisterHotKey(_windowHandle, HOTKEY_ID, mod, vk))
        {
            var error = Marshal.GetLastWin32Error();
            _source?.RemoveHook(HwndHook);
            _source = null;
            _windowHandle = IntPtr.Zero;
            throw new InvalidOperationException($"Failed to register hotkey {modifiers}+{key}. Win32 error code: {error}.");
        }

        _isRegistered = true;
    }

    public void Unregister()
    {
        _source?.RemoveHook(HwndHook);
        if (_isRegistered && _windowHandle != IntPtr.Zero)
        {
            UnregisterHotKey(_windowHandle, HOTKEY_ID);
        }

        _source = null;
        _windowHandle = IntPtr.Zero;
        _isRegistered = false;
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            _callback?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }
}
