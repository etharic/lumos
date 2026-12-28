using RedFilter.Models;

namespace RedFilter.Core;

public static class SchedulePolicy
{
    public static bool IsConfigured(ScheduleSettings schedule) =>
        schedule.Enabled &&
        schedule.Start is not null &&
        schedule.End is not null &&
        schedule.Start != schedule.End;

    public static bool IsActive(
        DateTime now,
        ScheduleSettings schedule)
    {
        if (!IsConfigured(schedule))
            return false;

        return IsActive(
            now.TimeOfDay,
            schedule.Start!.Value,
            schedule.End!.Value);
    }

    public static bool IsActive(
        TimeSpan now,
        TimeSpan start,
        TimeSpan end)
    {
        if (start == end)
            return false;

        if (start < end)
            return now >= start && now < end;

        return now >= start || now < end;
    }

    public static DateTime? NextBoundary(
        DateTime now,
        ScheduleSettings schedule)
    {
        if (!IsConfigured(schedule))
            return null;

        DateTime Next(TimeSpan time)
        {
            var candidate = now.Date + time;

            if (candidate <= now)
                candidate = candidate.AddDays(1);

            return candidate;
        }

        var start = Next(schedule.Start!.Value);
        var end = Next(schedule.End!.Value);

        return start < end ? start : end;
    }

    public static FilterState? ScheduledState(
        ScheduleSettings schedule)
    {
        if (!IsConfigured(schedule))
            return null;

        if (!Profiles.BuiltIns.TryGetValue(
                schedule.Profile,
                out var profile))
            return null;

        return profile.Validated() with
        {
            MasterEnabled = true
        };
    }
}