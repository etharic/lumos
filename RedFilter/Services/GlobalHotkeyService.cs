using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace RedFilter.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    const int HotkeyId = 0xBEEF, WM_HOTKEY = 0x0312;
    const uint MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, VK_R = 0x52;
    readonly HwndSource source;
    readonly Action action;
    bool registered;
    public bool IsRegistered => registered;

    public GlobalHotkeyService(Action action)
    {
        this.action = action;
        var parameters = new HwndSourceParameters("Lumos.HotkeyWindow") { Width = 0, Height = 0, WindowStyle = 0 };
        source = new HwndSource(parameters);
        source.AddHook(WndProc);
        registered = RegisterHotKey(source.Handle, HotkeyId, MOD_CONTROL | MOD_ALT, VK_R);
    }

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId) { action(); handled = true; }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (registered) { UnregisterHotKey(source.Handle, HotkeyId); registered = false; }
        source.RemoveHook(WndProc);
        source.Dispose();
    }

    [DllImport("user32.dll", SetLastError=true)] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint virtualKey);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
