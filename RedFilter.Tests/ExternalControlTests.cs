using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RedFilter.Models;
using RedFilter.Services;

namespace RedFilter.Tests;

[TestClass]
public class ExternalControlTests
{
    static long Field(long packed, int shift, int bits) => (packed >> shift) & ((1L << bits) - 1);

    [TestMethod]
    public void PackEncodesFlagsValuesAndMarker()
    {
        var s = new FilterState(MasterEnabled: true, ColorMode: ColorMode.Red, RedIntensity: 73.4, WhitePointEnabled: true, WhitePointStrength: 41.3);
        long p = ExternalControlService.Pack(s);
        Assert.AreEqual(ExternalControlService.ProtocolMarker, p & (0xFFFL << 20));
        Assert.AreEqual(1, Field(p, 0, 1));
        Assert.AreEqual(1, Field(p, 1, 1));
        Assert.AreEqual(1, Field(p, 2, 1));
        Assert.AreEqual(734, Field(p, 4, 10));
        Assert.AreEqual(413, Field(p, 32, 10));
    }

    [TestMethod]
    public void PackOffStateAndWarmthMode()
    {
        long p = ExternalControlService.Pack(new FilterState(MasterEnabled: false, ColorMode: ColorMode.Warmth, WhitePointEnabled: false, RedIntensity: 100, WhitePointStrength: 0));
        Assert.AreEqual(0, Field(p, 0, 3));
        Assert.AreEqual(1000, Field(p, 4, 10));
        Assert.AreEqual(0, Field(p, 32, 10));
        Assert.AreNotEqual(0, p, "a valid reply is never 0, so 0 can mean failure");
    }

    [TestMethod]
    public void WindowMessageRoundTrip()
    {
        // HwndSource needs an STA thread with a dispatcher.
        Exception? failure = null;
        var t = new Thread(() =>
        {
            try
            {
                var calls = new List<(int, double)>();
                var state = new FilterState(MasterEnabled: true, ColorMode: ColorMode.Red, RedIntensity: 50, WhitePointEnabled: true, WhitePointStrength: 20);
                using var service = new ExternalControlService((cmd, value) =>
                {
                    calls.Add((cmd, value));
                    if (cmd == ExternalControlService.CommandSetRedIntensity) state = state with { RedIntensity = value };
                    if (cmd == ExternalControlService.CommandSetWhitePoint) state = state with { WhitePointStrength = value };
                    return state;
                });
                IntPtr hwnd = FindWindow(null, ExternalControlService.WindowName);
                Assert.AreNotEqual(IntPtr.Zero, hwnd, "control window not found");
                uint msg = RegisterWindowMessage(ExternalControlService.MessageName);

                long q = SendMessage(hwnd, msg, (IntPtr)ExternalControlService.CommandQuery, IntPtr.Zero).ToInt64();
                Assert.AreEqual(500, Field(q, 4, 10));

                long r = SendMessage(hwnd, msg, (IntPtr)ExternalControlService.CommandSetRedIntensity, (IntPtr)655).ToInt64();
                Assert.AreEqual(655, Field(r, 4, 10));

                long w = SendMessage(hwnd, msg, (IntPtr)ExternalControlService.CommandSetWhitePoint, (IntPtr)5000).ToInt64();
                Assert.AreEqual(1000, Field(w, 32, 10), "values are clamped to 100%");

                CollectionAssert.AreEqual(new[] { (0, 0.0), (1, 65.5), (2, 100.0) }, calls);
            }
            catch (Exception ex) { failure = ex; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (failure != null) throw failure;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string? cls, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
}
