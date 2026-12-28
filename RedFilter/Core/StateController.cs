using RedFilter.Models;
using RedFilter.Platform;

namespace RedFilter.Core;

public sealed class StateController
{
    private readonly IDisplayRenderer renderer;
    private readonly object gate = new();

    public FilterState Desired { get; private set; }
    public FilterState? LastApplied { get; private set; }
    public string Status => renderer.Status;

    public event Action? Changed;

    public StateController(
        IDisplayRenderer renderer,
        FilterState initial)
    {
        this.renderer = renderer;
        Desired = initial.Validated();
    }

    public void Set(Func<FilterState, FilterState> change)
    {
        lock (gate)
        {
            var next = change(Desired).Validated();
            ApplyStateLocked(next);
        }

        Changed?.Invoke();
    }

    public void Replace(FilterState state)
    {
        lock (gate)
        {
            ApplyStateLocked(state.Validated());
        }

        Changed?.Invoke();
    }

    public void Apply()
    {
        lock (gate)
        {
            ApplyStateLocked(Desired);
        }

        Changed?.Invoke();
    }

    private void ApplyStateLocked(FilterState next)
    {
        var matrix = ColorReferenceEngine.Compose(next);

        // Do not claim the new desired/applied state until
        // the renderer has successfully accepted it.
        renderer.Apply(matrix);

        Desired = next;
        LastApplied = next;
    }

    public void EmergencyReset()
    {
        lock (gate)
        {
            // Again, only mutate application state after the
            // renderer operation succeeds.
            renderer.RestoreBaseline(forceNormal: true);

            Desired = Desired with { MasterEnabled = false };
            LastApplied = Desired;
        }

        Changed?.Invoke();
    }
}