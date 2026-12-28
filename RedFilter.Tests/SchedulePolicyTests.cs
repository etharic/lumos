using Microsoft.VisualStudio.TestTools.UnitTesting;
using RedFilter.Core;
using RedFilter.Models;

namespace RedFilter.Tests;

[TestClass]
public class SchedulePolicyTests
{
    [TestMethod]
    public void DisabledSchedule_IsNotConfigured()
    {
        var schedule = new ScheduleSettings(
            Enabled: false,
            Start: new TimeSpan(21, 0, 0),
            End: new TimeSpan(7, 0, 0));

        Assert.IsFalse(
            SchedulePolicy.IsConfigured(schedule));
    }

    [TestMethod]
    public void MissingTimes_AreNotConfigured()
    {
        Assert.IsFalse(
            SchedulePolicy.IsConfigured(
                new ScheduleSettings(
                    true, null,
                    new TimeSpan(7, 0, 0))));

        Assert.IsFalse(
            SchedulePolicy.IsConfigured(
                new ScheduleSettings(
                    true,
                    new TimeSpan(21, 0, 0),
                    null)));
    }

    [TestMethod]
    public void EqualTimes_AreNotConfigured()
    {
        var time = new TimeSpan(8, 0, 0);

        Assert.IsFalse(
            SchedulePolicy.IsConfigured(
                new ScheduleSettings(
                    true, time, time)));
    }

    [TestMethod]
    public void ValidSchedule_IsConfigured()
    {
        Assert.IsTrue(
            SchedulePolicy.IsConfigured(
                new ScheduleSettings(
                    true,
                    new TimeSpan(21, 0, 0),
                    new TimeSpan(7, 0, 0))));
    }

    [TestMethod]
    public void ScheduledState_UsesRequestedProfile()
    {
        var schedule = new ScheduleSettings(
            true,
            new TimeSpan(21, 0, 0),
            new TimeSpan(7, 0, 0),
            "Amber Night");

        var result =
            SchedulePolicy.ScheduledState(schedule);

        Assert.IsNotNull(result);
        Assert.IsTrue(result.MasterEnabled);
        Assert.AreEqual(
            ColorMode.Warmth,
            result.ColorMode);
        Assert.AreEqual(92d, result.Warmth);
    }

    [TestMethod]
    public void UnknownProfile_ReturnsNoScheduledState()
    {
        var schedule = new ScheduleSettings(
            true,
            new TimeSpan(21, 0, 0),
            new TimeSpan(7, 0, 0),
            "Does Not Exist");

        Assert.IsNull(
            SchedulePolicy.ScheduledState(schedule));
    }

    [TestMethod]
    public void ExactStart_IsActive()
    {
        var schedule = new ScheduleSettings(
            true,
            new TimeSpan(21, 0, 0),
            new TimeSpan(7, 0, 0));

        Assert.IsTrue(
            SchedulePolicy.IsActive(
                new DateTime(
                    2026, 10, 22, 21, 0, 0),
                schedule));
    }

    [TestMethod]
    public void ExactEnd_IsInactive()
    {
        var schedule = new ScheduleSettings(
            true,
            new TimeSpan(21, 0, 0),
            new TimeSpan(7, 0, 0));

        Assert.IsFalse(
            SchedulePolicy.IsActive(
                new DateTime(
                    2026, 10, 23, 7, 0, 0),
                schedule));
    }

    [TestMethod]
    public void NextBoundary_FromExactBoundaryMovesForward()
    {
        var schedule = new ScheduleSettings(
            true,
            new TimeSpan(21, 0, 0),
            new TimeSpan(7, 0, 0));

        var now =
            new DateTime(
                2026, 10, 22, 21, 0, 0);

        Assert.AreEqual(
            new DateTime(
                2026, 10, 23, 7, 0, 0),
            SchedulePolicy.NextBoundary(
                now, schedule));
    }
}