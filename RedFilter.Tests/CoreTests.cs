using Microsoft.VisualStudio.TestTools.UnitTesting;
using RedFilter.Core;
using RedFilter.Models;
using RedFilter.Services;

namespace RedFilter.Tests;

[TestClass]
public class CoreTests
{
    [TestMethod]
    public void Validation_ClampsAllNumericSettings()
    {
        var state = new FilterState(
            RedIntensity: -10,
            RedBrightness: 150,
            Warmth: -1,
            WhitePointStrength: 101,
            AlgorithmVersion: 0);

        var result = state.Validated();

        Assert.AreEqual(0d, result.RedIntensity);
        Assert.AreEqual(100d, result.RedBrightness);
        Assert.AreEqual(0d, result.Warmth);
        Assert.AreEqual(100d, result.WhitePointStrength);
        Assert.AreEqual(1, result.AlgorithmVersion);
    }

    [TestMethod]
    public void MasterOff_AlwaysProducesIdentity()
    {
        foreach (var grayscale in new[] { false, true })
        foreach (var mode in Enum.GetValues<ColorMode>())
        foreach (var whitePoint in new[] { false, true })
        {
            var state = new FilterState(
                MasterEnabled: false,
                GrayscaleEnabled: grayscale,
                ColorMode: mode,
                RedIntensity: 100,
                RedBrightness: 20,
                Warmth: 100,
                WhitePointEnabled: whitePoint,
                WhitePointStrength: 100);

            Assert.IsTrue(
                ColorReferenceEngine.Compose(state)
                    .NearlyEquals(ColorMatrix.Identity));
        }
    }

    [TestMethod]
    public void ExactlyTwelveCanonicalFilterConfigurationsExist()
    {
        int count = 0;

        foreach (var grayscale in new[] { false, true })
        foreach (var mode in Enum.GetValues<ColorMode>())
        foreach (var whitePoint in new[] { false, true })
            count++;

        Assert.AreEqual(12, count);
    }

    [TestMethod]
    public void ColorMode_MakesRedAndWarmthMutuallyExclusiveByConstruction()
    {
        var red = new FilterState(ColorMode: ColorMode.Red);
        var warm = red with { ColorMode = ColorMode.Warmth };

        Assert.AreEqual(ColorMode.Red, red.ColorMode);
        Assert.AreEqual(ColorMode.Warmth, warm.ColorMode);
        Assert.AreNotEqual(ColorMode.Red, warm.ColorMode);
    }

    [TestMethod]
    public void Grayscale_HasExpectedReferenceCoefficients()
    {
        var m = ColorReferenceEngine.Grayscale().M;

        Assert.AreEqual(.2126, m[0], 1e-10);
        Assert.AreEqual(.7152, m[5], 1e-10);
        Assert.AreEqual(.0722, m[10], 1e-10);

        Assert.AreEqual(m[0], m[1], 1e-10);
        Assert.AreEqual(m[0], m[2], 1e-10);
        Assert.AreEqual(m[5], m[6], 1e-10);
        Assert.AreEqual(m[5], m[7], 1e-10);
        Assert.AreEqual(m[10], m[11], 1e-10);
        Assert.AreEqual(m[10], m[12], 1e-10);
    }

    [TestMethod]
    public void ZeroStrengthRed_IsIdentity()
    {
        Assert.IsTrue(
            ColorReferenceEngine.Red(0, 75)
                .NearlyEquals(ColorMatrix.Identity));
    }

    [TestMethod]
    public void ZeroWarmth_IsIdentity()
    {
        Assert.IsTrue(
            ColorReferenceEngine.Warmth(0)
                .NearlyEquals(ColorMatrix.Identity));
    }

    [TestMethod]
    public void ZeroWhitePointReduction_IsIdentity()
    {
        Assert.IsTrue(
            ColorReferenceEngine.ReduceWhitePoint(0)
                .NearlyEquals(ColorMatrix.Identity));
    }

    [TestMethod]
    public void WhitePointReduction_IsMonotonic()
    {
        var zero = ColorReferenceEngine.ReduceWhitePoint(0).M[0];
        var fifty = ColorReferenceEngine.ReduceWhitePoint(50).M[0];
        var hundred = ColorReferenceEngine.ReduceWhitePoint(100).M[0];

        Assert.IsTrue(zero > fifty);
        Assert.IsTrue(fifty > hundred);
        Assert.AreEqual(1.0, zero, 1e-10);
        Assert.AreEqual(.25, hundred, 1e-10);
    }

    [TestMethod]
    public void Warmth_NeverIncreasesBlueOrGreen()
    {
        double previousGreen = 1;
        double previousBlue = 1;

        for (int strength = 0; strength <= 100; strength++)
        {
            var m = ColorReferenceEngine.Warmth(strength).M;

            Assert.IsTrue(m[6] <= previousGreen + 1e-10);
            Assert.IsTrue(m[12] <= previousBlue + 1e-10);

            previousGreen = m[6];
            previousBlue = m[12];
        }
    }

    [TestMethod]
    public void Compose_UsesSpecifiedFixedOrder()
    {
        var state = new FilterState(
            MasterEnabled: true,
            GrayscaleEnabled: true,
            ColorMode: ColorMode.Red,
            RedIntensity: 80,
            RedBrightness: 60,
            WhitePointEnabled: true,
            WhitePointStrength: 40);

        var expected =
            ColorMatrix.Identity
            * ColorReferenceEngine.Grayscale()
            * ColorReferenceEngine.Red(80, 60)
            * ColorReferenceEngine.ReduceWhitePoint(40);

        Assert.IsTrue(
            ColorReferenceEngine.Compose(state)
                .NearlyEquals(expected));
    }

    [TestMethod]
    public void Composition_IsDeterministic()
    {
        var state = new FilterState(
            MasterEnabled: true,
            GrayscaleEnabled: true,
            ColorMode: ColorMode.Warmth,
            Warmth: 73,
            WhitePointEnabled: true,
            WhitePointStrength: 41);

        var first = ColorReferenceEngine.Compose(state);

        for (int i = 0; i < 100; i++)
            Assert.IsTrue(
                first.NearlyEquals(
                    ColorReferenceEngine.Compose(state)));
    }

    [TestMethod]
    public void AllTwelveConfigurations_ComposeSuccessfully()
    {
        foreach (var grayscale in new[] { false, true })
        foreach (var mode in Enum.GetValues<ColorMode>())
        foreach (var whitePoint in new[] { false, true })
        {
            var state = new FilterState(
                MasterEnabled: true,
                GrayscaleEnabled: grayscale,
                ColorMode: mode,
                RedIntensity: 77,
                RedBrightness: 63,
                Warmth: 71,
                WhitePointEnabled: whitePoint,
                WhitePointStrength: 38);

            var result = ColorReferenceEngine.Compose(state);

            Assert.AreEqual(25, result.M.Length);

            foreach (var value in result.M)
            {
                Assert.IsFalse(double.IsNaN(value));
                Assert.IsFalse(double.IsInfinity(value));
            }
        }
    }

    [TestMethod]
    public void EveryBuiltInProfile_IsValid()
    {
        Assert.IsTrue(Profiles.BuiltIns.Count >= 5);

        foreach (var profile in Profiles.BuiltIns.Values)
        {
            Assert.AreEqual(profile.Validated(), profile);
            Assert.IsTrue(profile.MasterEnabled);
            Assert.IsTrue(Enum.IsDefined(profile.ColorMode));
        }
    }

    [TestMethod]
    public void Schedule_SameDayIntervalWorks()
    {
        var start = new TimeSpan(9, 0, 0);
        var end = new TimeSpan(17, 0, 0);

        Assert.IsFalse(SchedulePolicy.IsActive(
            new TimeSpan(8, 59, 59), start, end));

        Assert.IsTrue(SchedulePolicy.IsActive(
            new TimeSpan(9, 0, 0), start, end));

        Assert.IsTrue(SchedulePolicy.IsActive(
            new TimeSpan(12, 0, 0), start, end));

        Assert.IsFalse(SchedulePolicy.IsActive(
            new TimeSpan(17, 0, 0), start, end));
    }

    [TestMethod]
    public void Schedule_OvernightIntervalWorks()
    {
        var start = new TimeSpan(21, 0, 0);
        var end = new TimeSpan(7, 0, 0);

        Assert.IsTrue(SchedulePolicy.IsActive(
            new TimeSpan(23, 0, 0), start, end));

        Assert.IsTrue(SchedulePolicy.IsActive(
            new TimeSpan(6, 59, 59), start, end));

        Assert.IsFalse(SchedulePolicy.IsActive(
            new TimeSpan(12, 0, 0), start, end));

        Assert.IsFalse(SchedulePolicy.IsActive(
            new TimeSpan(7, 0, 0), start, end));
    }

    [TestMethod]
    public void Schedule_EqualStartEnd_IsInactive()
    {
        var t = new TimeSpan(8, 0, 0);

        Assert.IsFalse(
            SchedulePolicy.IsActive(t, t, t));

        Assert.IsFalse(
            SchedulePolicy.IsActive(
                new TimeSpan(12, 0, 0), t, t));
    }

    [TestMethod]
    public void Schedule_NextBoundary_IsCorrect()
    {
        var schedule = new ScheduleSettings(
            true,
            new TimeSpan(21, 0, 0),
            new TimeSpan(7, 0, 0));

        var morning =
            new DateTime(2026, 10, 22, 6, 0, 0);

        var evening =
            new DateTime(2026, 10, 22, 22, 0, 0);

        Assert.AreEqual(
            new DateTime(2026, 10, 22, 7, 0, 0),
            SchedulePolicy.NextBoundary(
                morning, schedule));

        Assert.AreEqual(
            new DateTime(2026, 10, 23, 7, 0, 0),
            SchedulePolicy.NextBoundary(
                evening, schedule));
    }

    [TestMethod]
    public void DisabledSchedule_HasNoBoundary()
    {
        var schedule = new ScheduleSettings(
            false,
            new TimeSpan(21, 0, 0),
            new TimeSpan(7, 0, 0));

        Assert.IsNull(
            SchedulePolicy.NextBoundary(
                DateTime.Now, schedule));
    }

    [TestMethod]
    public void ColorMatrixIdentity_IsNeutralForMultiplication()
    {
        var source =
            ColorReferenceEngine.Warmth(73)
            * ColorReferenceEngine.ReduceWhitePoint(42);

        Assert.IsTrue(
            (ColorMatrix.Identity * source)
                .NearlyEquals(source));

        Assert.IsTrue(
            (source * ColorMatrix.Identity)
                .NearlyEquals(source));
    }
}
[TestClass]
public class LumosPersistenceTests
{
    [TestMethod]
    public void RememberedCustomConfiguration_AlwaysStartsMasterOff()
    {
        var custom = new FilterState(true, true, ColorMode.Red, 88, 57, 31, true, 44);
        var settings = new AppSettings(Custom: custom, SelectedProfile: "Custom");
        var remembered = settings.RememberedConfiguration;
        Assert.IsFalse(remembered.MasterEnabled);
        Assert.IsTrue(remembered.GrayscaleEnabled);
        Assert.AreEqual(ColorMode.Red, remembered.ColorMode);
        Assert.AreEqual(88d, remembered.RedIntensity);
        Assert.AreEqual(57d, remembered.RedBrightness);
        Assert.IsTrue(remembered.WhitePointEnabled);
    }

    [TestMethod]
    public void RememberedBuiltInProfile_AlwaysStartsMasterOff()
    {
        var settings = new AppSettings(SelectedProfile: "Deep Red Night");
        var remembered = settings.RememberedConfiguration;
        Assert.IsFalse(remembered.MasterEnabled);
        Assert.AreEqual(ColorMode.Red, remembered.ColorMode);
        Assert.AreEqual(100d, remembered.RedIntensity);
        Assert.AreEqual(55d, remembered.RedBrightness);
        Assert.IsTrue(remembered.WhitePointEnabled);
        Assert.AreEqual(55d, remembered.WhitePointStrength);
    }

    [TestMethod]
    public void UnknownProfile_FallsBackToCustom()
    {
        var custom = new FilterState(false, true, ColorMode.None, Warmth: 67);
        var settings = new AppSettings(Custom: custom, SelectedProfile: "Missing");
        Assert.AreEqual("Custom", settings.EffectiveProfile);
        Assert.AreEqual(settings.EffectiveCustom, settings.RememberedConfiguration);
    }
}
