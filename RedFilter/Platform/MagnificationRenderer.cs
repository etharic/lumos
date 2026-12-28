using System.Runtime.InteropServices;
using RedFilter.Core;
namespace RedFilter.Platform;
public sealed class MagnificationRenderer : IDisplayRenderer
{
    bool initialized; ColorMatrix baseline=ColorMatrix.Identity; ColorMatrix lastApplied=ColorMatrix.Identity; bool hasBaseline;
    public string Status { get; private set; }="Not initialized";
    public void Initialize()
    {
        if(initialized)return; if(!Environment.Is64BitProcess) throw new PlatformNotSupportedException("Lumos requires a native 64-bit process; Magnification API is unsupported under WOW64.");
        if(!MagInitialize()) throw Native("MagInitialize failed"); initialized=true;
        if(TryRead(out var current)){baseline=current;hasBaseline=true;} Status="Ready";
    }
    public void Apply(ColorMatrix matrix)
    {
        Initialize(); var f=matrix.ToFloat(); if(!MagSetFullscreenColorEffect(f)) throw Native("Windows rejected the fullscreen color effect"); lastApplied=matrix;
        if(TryRead(out var actual) && !actual.NearlyEquals(matrix,1e-3)) Status="Degraded: display state changed externally"; else Status="Applied";
    }
    public bool IsStillOurs() => !initialized || !TryRead(out var actual) || actual.NearlyEquals(lastApplied,1e-3);
    public void RestoreBaseline(bool forceNormal=false)
    {
        if(!initialized)return;
        // Cooperative policy: only restore baseline if current state still matches what we last applied. Emergency reset may force identity.
        if(forceNormal) MagSetFullscreenColorEffect(ColorMatrix.Identity.ToFloat());
        else if(IsStillOurs()) MagSetFullscreenColorEffect((hasBaseline?baseline:ColorMatrix.Identity).ToFloat());
        Status="Restored";
    }
    public bool TryRead(out ColorMatrix matrix)
    {
        var f=new float[25]; if(initialized && MagGetFullscreenColorEffect(f)){matrix=new(f.Select(x=>(double)x).ToArray());return true;} matrix=ColorMatrix.Identity;return false;
    }
    public void Dispose(){ if(initialized){RestoreBaseline();MagUninitialize();initialized=false;} }
    static Exception Native(string message)=>new InvalidOperationException($"{message} (Win32 {Marshal.GetLastWin32Error()}).");
    [DllImport("Magnification.dll",SetLastError=true)] static extern bool MagInitialize();
    [DllImport("Magnification.dll",SetLastError=true)] static extern bool MagUninitialize();
    [DllImport("Magnification.dll",SetLastError=true)] static extern bool MagSetFullscreenColorEffect([In] float[] effect);
    [DllImport("Magnification.dll",SetLastError=true)] static extern bool MagGetFullscreenColorEffect([Out] float[] effect);
}
