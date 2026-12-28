using System.Runtime.InteropServices;
using System.Windows.Interop;
using RedFilter.Models;

namespace RedFilter.Services;

/// <summary>
/// Lets another local app (Touchpad Edges) read Lumos's filter state and move the
/// Red intensity and White point sliders, exactly as if the user had dragged them.
///
/// Protocol v1:
///  - Hidden window titled <see cref="WindowName"/> (find it with FindWindow).
///  - Send it the registered message <see cref="MessageName"/>.
///    wParam = command: 0 query, 1 set red intensity, 2 set white point strength.
///    lParam = new value in tenths of a percent (0..1000); ignored for query.
///  - Return value = packed state after the command (see <see cref="Pack"/>), 0 on failure.
/// Set commands only take effect while the master filter is on and the matching filter is
/// selected (Red Tint mode / Reduce White Point); otherwise the state is returned unchanged.
/// </summary>
public sealed class ExternalControlService : IDisposable
{
    public const string WindowName = "Lumos.ControlWindow";
    public const string MessageName = "Lumos.Control.v1";
    public const int CommandQuery = 0, CommandSetRedIntensity = 1, CommandSetWhitePoint = 2;
    public const long ProtocolMarker = 0x4C1L << 20; // 'L' + version 1, in bits 20..31

    readonly HwndSource source;
    readonly uint message;
    readonly Func<int, double, FilterState> handler;

    public bool IsAvailable => message != 0;

    public ExternalControlService(Func<int, double, FilterState> handler)
    {
        this.handler = handler;
        message = RegisterWindowMessage(MessageName);
        var parameters = new HwndSourceParameters(WindowName) { Width = 0, Height = 0, WindowStyle = 0 };
        source = new HwndSource(parameters);
        source.AddHook(WndProc);
    }

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == 0 || unchecked((uint)msg) != message) return IntPtr.Zero;
        handled = true;
        try
        {
            int command = unchecked((int)wParam.ToInt64());
            double value = Math.Clamp(lParam.ToInt64(), 0, 1000) / 10.0;
            return new IntPtr(Pack(handler(command, value)));
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    /// <summary>
    /// bit 0 master on, bit 1 Red Tint mode, bit 2 Reduce White Point on,
    /// bits 4..13 red intensity (tenths of %), bits 14..19 unused,
    /// bits 20..31 protocol marker; white point (tenths of %) in bits 32..41.
    /// </summary>
    public static long Pack(FilterState raw)
    {
        var s = raw.Validated();
        long bits = ProtocolMarker;
        if (s.MasterEnabled) bits |= 1;
        if (s.ColorMode == ColorMode.Red) bits |= 2;
        if (s.WhitePointEnabled) bits |= 4;
        bits |= (long)Math.Round(s.RedIntensity * 10) << 4;
        bits |= (long)Math.Round(s.WhitePointStrength * 10) << 32;
        return bits;
    }

    public void Dispose()
    {
        source.RemoveHook(WndProc);
        source.Dispose();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint RegisterWindowMessage(string name);
}
