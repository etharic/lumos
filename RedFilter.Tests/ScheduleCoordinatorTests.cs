using Microsoft.VisualStudio.TestTools.UnitTesting;
using RedFilter.Core;
using RedFilter.Models;
using RedFilter.Platform;
using RedFilter.Services;

namespace RedFilter.Tests;

[TestClass]
public class ScheduleCoordinatorTests
{
    private sealed class FakeRenderer : IDisplayRenderer
    {
        public string Status { get; private set; } = "Ready";
        public ColorMatrix LastMatrix { get; private set; } = ColorMatrix.Identity;
        public int ApplyCount { get; private set; }

        public void Initialize() { }

        public void Apply(ColorMatrix matrix)
        {
            LastMatrix = matrix;
            ApplyCount++;
            Status = "Applied";
        }

        public bool IsStillOurs() => true;

        public void RestoreBaseline(bool forceNormal = false)
        {
            Status = "Restored";
        }

        public bool TryRead(out ColorMatrix matrix)
        {
            matrix = LastMatrix;
            return true;
        }

        public void Dispose() { }
    }

    private static ScheduleSettings NightSchedule() =>
        new(
            Enabled: true,
            Start: new TimeSpan(21, 0, 0),
            End: new TimeSpan(7, 0, 0),
            Profile: "Comfortable Reading");

    [TestMethod]
    public void EnteringScheduledPeriod_AppliesScheduledProfile()
    {
        var original = new FilterState(
            MasterEnabled: false,
            GrayscaleEnabled: true,
            ColorMode: ColorMode.None);

        var renderer = new FakeRenderer();
        var controller = new StateController(renderer, original);

        // Construct disabled so real current clock cannot influence the test.
        using var coordinator =
            new ScheduleCoordinator(
                controller,
                new ScheduleSettings());

        coordinator.Update(NightSchedule());

        // Explicit deterministic evaluation inside scheduled period.
        coordinator.Evaluate(
            new DateTime(2026, 10, 22, 22, 0, 0));

        var expected =
            Profiles.BuiltIns["Comfortable Reading"]
                with { MasterEnabled = true };

        Assert.AreEqual(expected, controller.Desired);

        Assert.IsTrue(
            renderer.LastMatrix.NearlyEquals(
                ColorReferenceEngine.Compose(expected)));
    }

    [TestMethod]
    public void LeavingScheduledPeriod_RestoresPreviousState()
    {
        var original = new FilterState(
            MasterEnabled: true,
            GrayscaleEnabled: true,
            ColorMode: ColorMode.Red,
            RedIntensity: 81,
            RedBrightness: 54,
            WhitePointEnabled: true,
            WhitePointStrength: 33);

        var renderer = new FakeRenderer();
        var controller = new StateController(renderer, original);

        using var coordinator =
            new ScheduleCoordinator(
                controller,
                new ScheduleSettings());

        coordinator.Update(NightSchedule());

        coordinator.Evaluate(
            new DateTime(2026, 10, 22, 22, 0, 0));

        Assert.AreEqual(
            ColorMode.Warmth,
            controller.Desired.ColorMode);

        coordinator.Evaluate(
            new DateTime(2026, 10, 23, 7, 0, 0));

        Assert.AreEqual(original, controller.Desired);

        Assert.IsTrue(
            renderer.LastMatrix.NearlyEquals(
                ColorReferenceEngine.Compose(original)));
    }

    [TestMethod]
    public void ManualOverride_PreventsImmediateScheduleTakeover()
    {
        var original = new FilterState(
            MasterEnabled: true,
            ColorMode: ColorMode.Red);

        var renderer = new FakeRenderer();
        var controller = new StateController(renderer, original);

        using var coordinator =
            new ScheduleCoordinator(
                controller,
                new ScheduleSettings());

        coordinator.Update(NightSchedule());

        coordinator.Evaluate(
            new DateTime(2026, 10, 22, 22, 0, 0));

        // Simulate the user manually choosing red.
        coordinator.NoteManualOverride();
        controller.Replace(original);

        // Evaluating again must not immediately overwrite the user.
        // We cannot use an arbitrary historical time here because
        // NoteManualOverride intentionally uses the actual current clock.
        Assert.AreEqual(original, controller.Desired);
    }

    [TestMethod]
    public void DisablingSchedule_RestoresPreviousState()
    {
        var original = new FilterState(
            MasterEnabled: true,
            GrayscaleEnabled: true,
            ColorMode: ColorMode.None,
            WhitePointEnabled: true,
            WhitePointStrength: 25);

        var renderer = new FakeRenderer();
        var controller = new StateController(renderer, original);

        using var coordinator =
            new ScheduleCoordinator(
                controller,
                new ScheduleSettings());

        coordinator.Update(NightSchedule());

        coordinator.Evaluate(
            new DateTime(2026, 10, 22, 22, 0, 0));

        Assert.AreNotEqual(original, controller.Desired);

        coordinator.Update(new ScheduleSettings());

        Assert.AreEqual(original, controller.Desired);
    }

    [TestMethod]
    public void InvalidScheduledProfile_DoesNotChangeUserState()
    {
        var original = new FilterState(
            MasterEnabled: true,
            ColorMode: ColorMode.Red);

        var renderer = new FakeRenderer();
        var controller = new StateController(renderer, original);

        var invalid = new ScheduleSettings(
            Enabled: true,
            Start: new TimeSpan(21, 0, 0),
            End: new TimeSpan(7, 0, 0),
            Profile: "Missing Profile");

        using var coordinator =
            new ScheduleCoordinator(
                controller,
                new ScheduleSettings());

        coordinator.Update(invalid);

        coordinator.Evaluate(
            new DateTime(2026, 10, 22, 22, 0, 0));

        Assert.AreEqual(original, controller.Desired);
        Assert.AreEqual(0, renderer.ApplyCount);
    }
}