using MedView.App.Services;
using MedView.App.ViewModels;
using MedView.Core.Annotations;
using MedView.Core.Geometry;

namespace MedView.Tests;

public class DistanceMeasurementTests
{
    [Test]
    public void MeasureDistance_SquareSpacing_ComputesExactMillimeters()
    {
        // 3-4-5 right triangle in pixels * 0.5 mm/px = 2.5 mm
        var res = DistanceCalculator.MeasureDistance(
            new Point2D(10, 20),
            new Point2D(13, 24),
            rowSpacingMm: 0.5,
            columnSpacingMm: 0.5);

        Assert.That(res.IsCalibrated, Is.True);
        Assert.That(res.PixelDistance, Is.EqualTo(5.0).Within(1e-9));
        Assert.That(res.Millimeters, Is.EqualTo(2.5).Within(1e-9));
        Assert.That(res.FormattedLabel, Is.EqualTo("2.5 mm"));
    }

    [Test]
    public void MeasureDistance_NonSquareAnisotropicSpacing_ScalesEachAxisSeparately()
    {
        // dx = 6 px * 0.5 colSpacing = 3.0 mm; dy = 5 px * 0.8 rowSpacing = 4.0 mm => 5.0 mm
        var res = DistanceCalculator.MeasureDistance(
            new Point2D(0, 0),
            new Point2D(6, 5),
            rowSpacingMm: 0.8,
            columnSpacingMm: 0.5);

        Assert.That(res.IsCalibrated, Is.True);
        Assert.That(res.Millimeters, Is.EqualTo(5.0).Within(1e-9));
        Assert.That(res.FormattedLabel, Is.EqualTo("5.0 mm"));
    }

    [Test]
    public void MeasureDistance_ZeroLengthLine_ReturnsZeroMillimeters()
    {
        var res = DistanceCalculator.MeasureDistance(
            new Point2D(42, 42),
            new Point2D(42, 42),
            rowSpacingMm: 0.5,
            columnSpacingMm: 0.5);

        Assert.That(res.IsCalibrated, Is.True);
        Assert.That(res.Millimeters, Is.EqualTo(0.0));
        Assert.That(res.FormattedLabel, Is.EqualTo("0.0 mm"));
    }

    [Test]
    public void MeasureDistance_MissingSpacing_FallsBackToUncalibratedPixels()
    {
        var res = DistanceCalculator.MeasureDistance(
            new Point2D(0, 0),
            new Point2D(30, 40),
            rowSpacingMm: null,
            columnSpacingMm: null);

        Assert.That(res.IsCalibrated, Is.False);
        Assert.That(res.Millimeters, Is.Null);
        Assert.That(res.PixelDistance, Is.EqualTo(50.0).Within(1e-9));
        Assert.That(res.FormattedLabel, Is.EqualTo("50.0 px (uncalibrated)"));
    }

    [Test]
    public async Task ViewModel_DrawsCalibratedLineMeasurementInMillimeters()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"medview_c7_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            string dcm = SyntheticDicomFactory.WriteSyntheticDicom(
                Path.Combine(dir, "cal.dcm"),
                100, 100,
                unsigned16: Enumerable.Repeat((ushort)1064, 10000).ToArray(),
                pixelSpacing: (0.5, 0.5));

            var vm = new MainViewModel(new DefaultDicomFileService(), new FakeDialogService());
            await vm.LoadFileAsync(dcm);
            vm.UpdateViewportSize(100, 100);
            vm.Zoom100Command.Execute(null); // Scale=1, offset=(0,0)

            vm.ActiveTool = ViewerTool.Line;
            vm.HandlePointerDown(new Point2D(10, 10), true, false, false);
            vm.HandlePointerMove(new Point2D(90, 10), true, false, false);
            vm.HandlePointerUp();

            var line = (LineMeasurement)vm.Annotations.Single();
            Assert.That(line.Label, Is.EqualTo("40.0 mm"));
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
