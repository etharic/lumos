using System.Windows.Threading;
using RedFilter.Core;
using RedFilter.Models;

namespace RedFilter.Services;

public sealed class ScheduleCoordinator : IDisposable
{
    private readonly StateController controller;
    private readonly DispatcherTimer timer = new();

    private ScheduleSettings schedule;
    private DateTime? manualOverrideUntil;

    private FilterState? preScheduleState;
    private bool scheduleOwnsState;

    public event Action? BoundaryApplied;

    public ScheduleCoordinator(
        StateController controller,
        ScheduleSettings schedule)
    {
        this.controller = controller;
        this.schedule = schedule;

        timer.Tick += (_, _) => Evaluate(DateTime.Now);

        // Evaluate immediately so launching during an active
        // scheduled period behaves correctly.
        Evaluate(DateTime.Now);
    }

    public void Update(ScheduleSettings value)
    {
        var now = DateTime.Now;

        // If the old schedule currently owns the state,
        // relinquish it before adopting a different policy.
        if (scheduleOwnsState)
            RestorePreScheduleState();

        schedule = value;
        manualOverrideUntil = null;

        Evaluate(now);
    }

    public void NoteManualOverride()
    {
        var now = DateTime.Now;

        manualOverrideUntil =
            SchedulePolicy.NextBoundary(now, schedule);

        // A manual action means the user now owns the
        // configuration. Do not later restore stale state.
        scheduleOwnsState = false;
        preScheduleState = null;

        Rearm(now);
    }

    internal void Evaluate(DateTime now)
    {
        if (!SchedulePolicy.IsConfigured(schedule))
        {
            if (scheduleOwnsState)
                RestorePreScheduleState();

            Rearm(now);
            return;
        }

        if (manualOverrideUntil is DateTime overrideUntil)
        {
            if (now < overrideUntil)
            {
                Rearm(now);
                return;
            }

            manualOverrideUntil = null;
        }

        if (SchedulePolicy.IsActive(now, schedule))
            EnterScheduledPeriod();
        else
            LeaveScheduledPeriod();

        Rearm(now);
    }

    private void EnterScheduledPeriod()
    {
        if (scheduleOwnsState)
            return;

        var scheduled =
            SchedulePolicy.ScheduledState(schedule);

        if (scheduled is null)
            return;

        preScheduleState = controller.Desired;
        scheduleOwnsState = true;

        try
        {
            controller.Replace(scheduled);
        }
        catch
        {
            scheduleOwnsState = false;
            preScheduleState = null;
            throw;
        }

        BoundaryApplied?.Invoke();
    }

    private void LeaveScheduledPeriod()
    {
        if (!scheduleOwnsState)
            return;

        RestorePreScheduleState();
    }

    private void RestorePreScheduleState()
    {
        var restore = preScheduleState;

        if (restore is null)
        {
            scheduleOwnsState = false;
            return;
        }

        // Keep ownership metadata until restoration actually
        // succeeds. A renderer failure must not lose recovery state.
        controller.Replace(restore);

        scheduleOwnsState = false;
        preScheduleState = null;

        BoundaryApplied?.Invoke();
    }

    private void Rearm(DateTime now)
    {
        timer.Stop();

        var next =
            SchedulePolicy.NextBoundary(now, schedule);

        if (next is null)
            return;

        var delay = next.Value - DateTime.Now;

        if (delay < TimeSpan.FromSeconds(1))
            delay = TimeSpan.FromSeconds(1);

        timer.Interval = delay;
        timer.Start();
    }

    public void Dispose()
    {
        timer.Stop();
    }
}