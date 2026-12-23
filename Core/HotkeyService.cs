using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Forms;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.Core;

public sealed class HotkeyService : IDisposable
{
    private const int HotkeyId = 0xDA17;
    private const int WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;
    private const int ErrorHotkeyAlreadyRegistered = 1409;
    private HwndSource? _source;
    private Action? _callback;
    private bool _registered;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public event EventHandler<string>? RegistrationFailed;

    public bool Register(Window window, AppSettings settings, Action onHotkey)
    {
        Unregister();
        var helper = new WindowInteropHelper(window);
        if (helper.Handle == IntPtr.Zero) return false;
        _source = HwndSource.FromHwnd(helper.Handle);
        if (_source is null) return false;
        _callback = () =>
        {
            if (window.Dispatcher.CheckAccess()) onHotkey();
            else window.Dispatcher.BeginInvoke(onHotkey);
        };
        _source.AddHook(WndProc);

        if (!Enum.TryParse<Keys>(settings.HotkeyKey, true, out var key) || key == Keys.None)
        {
            RegistrationFailed?.Invoke(this, "The selected key is not valid.");
            return false;
        }
        uint modifiers = ModNoRepeat;
        if (settings.HotkeyAlt) modifiers |= 0x0001;
        if (settings.HotkeyCtrl) modifiers |= 0x0002;
        if (settings.HotkeyShift) modifiers |= 0x0004;
        if (settings.HotkeyWin) modifiers |= 0x0008;
        if (!RegisterHotKey(helper.Handle, HotkeyId, modifiers, (uint)key))
        {
            int error = Marshal.GetLastWin32Error();
            string message = error == ErrorHotkeyAlreadyRegistered
                ? "This shortcut is already registered by another application. Choose a different shortcut."
                : new Win32Exception(error).Message;
            RegistrationFailed?.Invoke(this, message);
            return false;
        }
        _registered = true;
        return true;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            _callback?.Invoke();
        }
        return IntPtr.Zero;
    }

    public void Unregister()
    {
        if (_source is not null)
        {
            if (_registered) UnregisterHotKey(_source.Handle, HotkeyId);
            _source.RemoveHook(WndProc);
            _source = null;
        }
        _registered = false;
    }

    public void Dispose() => Unregister();
}
