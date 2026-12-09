using MedView.App.Services;
using MedView.App.ViewModels;
using MedView.Core.Annotations;
using MedView.Core.Geometry;

namespace MedView.Tests;

public class AnnotationTests
{
    [Test]
    public void AllFiveAnnotationTypes_SupportDrawSelectMoveDeleteInImagePixels()
    {
        var rect = new RectangleAnnotation();
        rect.SetBounds(new Point2D(50, 60), new Point2D(10, 20));
        Assert.That(rect.X, Is.EqualTo(10));
        Assert.That(rect.Y, Is.EqualTo(20));
        Assert.That(rect.Width, Is.EqualTo(40));
        Assert.That(rect.Height, Is.EqualTo(40));
        Assert.That(rect.HitTest(new Point2D(30, 40), 4), Is.True);
        rect.Translate(5, -5);
        Assert.That(rect.X, Is.EqualTo(15));
        Assert.That(rect.Y, Is.EqualTo(15));

        var ellipse = new EllipseAnnotation();
        ellipse.SetBounds(new Point2D(100, 100), new Point2D(140, 140));
        Assert.That(ellipse.HitTest(new Point2D(120, 120), 2), Is.True);
        Assert.That(ellipse.HitTest(new Point2D(200, 200), 2), Is.False);
        ellipse.Translate(10, 10);
        Assert.That(ellipse.X, Is.EqualTo(110));

        var freehand = new FreehandAnnotation();
        for (int i = 0; i <= 20; i++)
            freehand.AddPoint(new Point2D(i * 5, 10 + (i == 10 ? 0.2 : 0)));
        Assert.That(freehand.Points.Count, Is.GreaterThan(5));
        freehand.Simplify(epsilon: 1.5);
        // Collinear points simplify down to endpoints
        Assert.That(freehand.Points.Count, Is.EqualTo(2));
        Assert.That(freehand.HitTest(new Point2D(50, 12), 5), Is.True);

        var line = new LineMeasurement { Start = new Point2D(10, 10), End = new Point2D(50, 10), Label = "40.0 px" };
        Assert.That(line.HitTest(new Point2D(30, 13), 5), Is.True);
        line.Translate(5, 5);
        Assert.That(line.Start, Is.EqualTo(new Point2D(15, 15)));

        var text = new TextAnnotation { Position = new Point2D(20, 30), Text = "Lesion" };
        Assert.That(text.HitTest(new Point2D(25, 35), 4), Is.True);
        text.Translate(3, 4);
        Assert.That(text.Position, Is.EqualTo(new Point2D(23, 34)));
    }

    [Test]
    public async Task ViewModel_DrawsSelectsMovesAndDeletesAnnotationsAcrossZoom()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"medview_c6_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            string path = SyntheticDicomFactory.WriteSyntheticDicom(
                Path.Combine(tempDir, "ct.dcm"),
                128, 128,
                unsigned16: Enumerable.Repeat((ushort)1064, 128 * 128).ToArray());

            var dialogs = new FakeDialogService { NextPromptResult = "Marker A" };
            var vm = new MainViewModel(new DefaultDicomFileService(), dialogs);
            await vm.LoadFileAsync(path);
            vm.UpdateViewportSize(512, 512);
            vm.Zoom100Command.Execute(null); // Scale = 1, centered at offset (192, 192)
            vm.HandleMouseWheel(new Point2D(256, 256), 120); // Zoom in

            // Draw rectangle in screen space
            vm.ActiveTool = ViewerTool.Rectangle;
            vm.HandlePointerDown(new Point2D(220, 220), true, false, false);
            vm.HandlePointerMove(new Point2D(260, 260), true, false, false);
            vm.HandlePointerUp();

            // Add text overlay away from the rectangle
            vm.ActiveTool = ViewerTool.Text;
            vm.HandlePointerDown(new Point2D(320, 320), true, false, false);

            Assert.That(vm.Annotations, Has.Count.EqualTo(2));
            Assert.That(vm.Annotations[0], Is.InstanceOf<RectangleAnnotation>());
            var createdRect = (RectangleAnnotation)vm.Annotations[0];
            double origX = createdRect.X;

            // Select & drag the rectangle
            vm.ActiveTool = ViewerTool.Select;
            vm.HandlePointerDown(new Point2D(240, 240), true, false, false);
            vm.HandlePointerMove(new Point2D(255, 240), true, false, false);
            vm.HandlePointerUp();

            Assert.That(vm.SelectedAnnotation, Is.SameAs(createdRect));
            Assert.That(createdRect.X, Is.GreaterThan(origX));

            vm.DeleteSelectedAnnotationCommand.Execute(null);
            Assert.That(vm.Annotations, Has.Count.EqualTo(1));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
