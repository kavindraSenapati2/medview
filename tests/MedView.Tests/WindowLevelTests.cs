using MedView.Core.Imaging;

namespace MedView.Tests;

public class WindowLevelTests
{
    [TestCase(-200.0, 40.0, 400.0, (byte)0)]
    [TestCase(-160.0, 40.0, 400.0, (byte)0)]     // exact low edge: 40 - 0.5 - 399/2 = -160.0
    [TestCase(39.5, 40.0, 400.0, (byte)128)]     // exact midpoint (c - 0.5 = 39.5) -> 0.5 * 255 -> 128
    [TestCase(239.0, 40.0, 400.0, (byte)255)]    // exact high edge: 40 - 0.5 + 399/2 = 239.0
    [TestCase(500.0, 40.0, 400.0, (byte)255)]
    public void MapValue_FollowsDicomPs33LinearFormulaAtEdges(
        double input, double center, double width, byte expected)
    {
        Assert.That(WindowLevelEngine.MapValue(input, center, width), Is.EqualTo(expected));
    }

    [Test]
    public void MapValue_WidthOne_BehavesAsSharpStepAndRejectsBelowOne()
    {
        // With width=1, c=50: lowEdge = highEdge = 49.5
        Assert.That(WindowLevelEngine.MapValue(49.5, 50.0, 1.0), Is.EqualTo(0));
        Assert.That(WindowLevelEngine.MapValue(49.6, 50.0, 1.0), Is.EqualTo(255));

        Assert.Throws<ArgumentOutOfRangeException>(() => WindowLevelEngine.MapValue(0.0, 40.0, 0.5));
        Assert.Throws<ArgumentOutOfRangeException>(() => WindowLevelEngine.MapValue(0.0, 40.0, 0.0));
    }

    [Test]
    public void Apply_InvertsCleanlyAndReusesProvidedSpanBuffer()
    {
        double[] input = [-160.0, 39.5, 239.0];
        byte[] buffer = new byte[3];

        WindowLevelEngine.Apply(input, buffer, center: 40.0, width: 400.0, invert: false);
        Assert.That(buffer, Is.EqualTo(new byte[] { 0, 128, 255 }));

        WindowLevelEngine.Apply(input, buffer, center: 40.0, width: 400.0, invert: true);
        Assert.That(buffer, Is.EqualTo(new byte[] { 255, 127, 0 }));
    }

    [Test]
    public void Presets_ContainExpectedClinicalDefaultsAndAreEditable()
    {
        var presets = WindowLevelPresets.CreateDefaults();
        Assert.That(presets, Has.Count.EqualTo(4));
        Assert.That(presets.Single(p => p.Name == "Soft tissue"), Is.EqualTo(new WindowLevelPreset("Soft tissue", 40, 400)));
        Assert.That(presets.Single(p => p.Name == "Brain"), Is.EqualTo(new WindowLevelPreset("Brain", 40, 80)));
        Assert.That(presets.Single(p => p.Name == "Lung"), Is.EqualTo(new WindowLevelPreset("Lung", -600, 1500)));
        Assert.That(presets.Single(p => p.Name == "Bone"), Is.EqualTo(new WindowLevelPreset("Bone", 400, 1800)));

        presets.Add(new WindowLevelPreset("Custom", 100, 200));
        Assert.That(presets, Has.Count.EqualTo(5));
    }
}
