using RedFilter.Core;

namespace RedFilter.Platform;

public interface IDisplayRenderer : IDisposable
{
    string Status { get; }

    void Initialize();
    void Apply(ColorMatrix matrix);
    bool IsStillOurs();
    void RestoreBaseline(bool forceNormal = false);
    bool TryRead(out ColorMatrix matrix);
}