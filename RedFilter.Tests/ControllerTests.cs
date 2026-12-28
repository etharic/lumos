using Microsoft.VisualStudio.TestTools.UnitTesting;
using RedFilter.Core;
using RedFilter.Models;
using RedFilter.Platform;

namespace RedFilter.Tests;

[TestClass]
public class ControllerTests
{
    private sealed class FakeRenderer : IDisplayRenderer
    {
        public string Status { get; private set; } = "Ready";
        public ColorMatrix LastMatrix { get; private set; } = ColorMatrix.Identity;
        public int ApplyCount { get; private set; }
        public int RestoreCount { get; private set; }
        public bool LastRestoreForcedNormal { get; private set; }

        public bool ThrowOnApply { get; set; }
        public bool ThrowOnRestore { get; set; }

        public void Initialize()
        {
        }

        public void Apply(ColorMatrix matrix)
        {
            if (ThrowOnApply)
                throw new InvalidOperationException("Simulated renderer failure.");

            LastMatrix = matrix;
            ApplyCount++;
            Status = "Applied";
        }

        public bool IsStillOurs() => true;

        public void RestoreBaseline(bool forceNormal = false)
        {
            if (ThrowOnRestore)
                throw new InvalidOperationException(
                    "Simulated restoration failure.");

            RestoreCount++;
            LastRestoreForcedNormal = forceNormal;
            Status = "Restored";
        }

        public bool TryRead(out ColorMatrix matrix)
        {
            matrix = LastMatrix;
            return true;
        }

        public void Dispose()
        {
        }
    }

    [TestMethod]
    public void Replace_AppliesExpectedCompositeMatrix()
    {
        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, new FilterState());

        var state = new FilterState(
            MasterEnabled: true,
            GrayscaleEnabled: true,
            ColorMode: ColorMode.Red,
            RedIntensity: 83,
            RedBrightness: 61,
            WhitePointEnabled: true,
            WhitePointStrength: 37);

        controller.Replace(state);

        var expected = ColorReferenceEngine.Compose(state);

        Assert.IsTrue(
            renderer.LastMatrix.NearlyEquals(expected));

        Assert.AreEqual(1, renderer.ApplyCount);
        Assert.AreEqual(state.Validated(), controller.Desired);
        Assert.AreEqual(state.Validated(), controller.LastApplied);
    }

    [TestMethod]
    public void Replace_RendererFailure_DoesNotCommitNewState()
    {
        var initial = new FilterState(
            MasterEnabled: false,
            ColorMode: ColorMode.None);

        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, initial);

        renderer.ThrowOnApply = true;

        var requested = initial with
        {
            MasterEnabled = true,
            ColorMode = ColorMode.Red
        };

        Assert.ThrowsException<InvalidOperationException>(
            () => controller.Replace(requested));

        Assert.AreEqual(initial.Validated(), controller.Desired);
        Assert.IsNull(controller.LastApplied);
    }

    [TestMethod]
    public void Set_RendererFailure_DoesNotCommitNewState()
    {
        var initial = new FilterState(
            MasterEnabled: false);

        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, initial);

        renderer.ThrowOnApply = true;

        Assert.ThrowsException<InvalidOperationException>(
            () => controller.Set(
                x => x with { MasterEnabled = true }));

        Assert.AreEqual(initial, controller.Desired);
        Assert.IsNull(controller.LastApplied);
    }

    [TestMethod]
    public void Apply_AppliesCurrentDesiredState()
    {
        var state = new FilterState(
            MasterEnabled: true,
            ColorMode: ColorMode.Warmth,
            Warmth: 64);

        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, state);

        controller.Apply();

        Assert.AreEqual(1, renderer.ApplyCount);

        Assert.IsTrue(
            renderer.LastMatrix.NearlyEquals(
                ColorReferenceEngine.Compose(state)));

        Assert.AreEqual(state.Validated(), controller.LastApplied);
    }

    [TestMethod]
    public void EmergencyReset_ForcesNormalAndDisablesMaster()
    {
        var state = new FilterState(
            MasterEnabled: true,
            GrayscaleEnabled: true,
            ColorMode: ColorMode.Red,
            WhitePointEnabled: true);

        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, state);

        controller.Apply();
        controller.EmergencyReset();

        Assert.AreEqual(1, renderer.RestoreCount);
        Assert.IsTrue(renderer.LastRestoreForcedNormal);
        Assert.IsFalse(controller.Desired.MasterEnabled);
        Assert.IsFalse(controller.LastApplied!.MasterEnabled);

        // Configuration is retained for later re-enabling.
        Assert.IsTrue(controller.Desired.GrayscaleEnabled);
        Assert.AreEqual(ColorMode.Red, controller.Desired.ColorMode);
        Assert.IsTrue(controller.Desired.WhitePointEnabled);
    }

    [TestMethod]
    public void EmergencyReset_RestoreFailure_DoesNotChangeState()
    {
        var state = new FilterState(
            MasterEnabled: true,
            ColorMode: ColorMode.Red);

        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, state);

        renderer.ThrowOnRestore = true;

        Assert.ThrowsException<InvalidOperationException>(
            () => controller.EmergencyReset());

        Assert.IsTrue(controller.Desired.MasterEnabled);
        Assert.AreEqual(ColorMode.Red, controller.Desired.ColorMode);
    }

    [TestMethod]
    public void Controller_ValidatesStateBeforeApplying()
    {
        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, new FilterState());

        controller.Replace(
            new FilterState(
                MasterEnabled: true,
                ColorMode: ColorMode.Red,
                RedIntensity: 999,
                RedBrightness: -20,
                WhitePointStrength: 500));

        Assert.AreEqual(100d, controller.Desired.RedIntensity);
        Assert.AreEqual(0d, controller.Desired.RedBrightness);
        Assert.AreEqual(100d, controller.Desired.WhitePointStrength);

        Assert.IsTrue(
            renderer.LastMatrix.NearlyEquals(
                ColorReferenceEngine.Compose(
                    controller.Desired)));
    }

    [TestMethod]
    public void Changed_IsRaisedOnlyAfterSuccessfulReplace()
    {
        var renderer = new FakeRenderer();
        var controller =
            new StateController(renderer, new FilterState());

        int count = 0;
        controller.Changed += () => count++;

        controller.Replace(
            new FilterState(MasterEnabled: true));

        Assert.AreEqual(1, count);

        renderer.ThrowOnApply = true;

        Assert.ThrowsException<InvalidOperationException>(
            () => controller.Replace(
                new FilterState(
                    MasterEnabled: true,
                    ColorMode: ColorMode.Red)));

        Assert.AreEqual(1, count);
    }
}