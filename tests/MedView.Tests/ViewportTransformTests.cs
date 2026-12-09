using MedView.Core.Geometry;

namespace MedView.Tests;

public class ViewportTransformTests
{
    [Test]
    public void ScreenToImageAndBack_IsExactInverse()
    {
        var t = new ViewportTransform();
        t.Set(scale: 2.5, offsetX: 40.0, offsetY: -15.0);

        var imagePt = new Point2D(123.4, 87.6);
        Point2D screenPt = t.ImageToScreen(imagePt);
        Point2D back = t.ScreenToImage(screenPt);

        Assert.That(back.X, Is.EqualTo(imagePt.X).Within(1e-9));
        Assert.That(back.Y, Is.EqualTo(imagePt.Y).Within(1e-9));
    }

    [Test]
    public void ZoomAroundCursor_KeepsImagePointUnderCursorFixed()
    {
        var t = new ViewportTransform();
        t.Set(scale: 1.5, offsetX: 100.0, offsetY: 50.0);

        var cursor = new Point2D(280.0, 210.0);
        Point2D beforeImage = t.ScreenToImage(cursor);

        t.ZoomAroundCursor(cursor, zoomFactor: 2.0);
        Point2D afterImage = t.ScreenToImage(cursor);

        Assert.That(t.Scale, Is.EqualTo(3.0).Within(1e-9));
        Assert.That(afterImage.X, Is.EqualTo(beforeImage.X).Within(1e-9));
        Assert.That(afterImage.Y, Is.EqualTo(beforeImage.Y).Within(1e-9));
    }

    [Test]
    public void ZoomAroundCursor_ClampsBetween10PercentAnd3200Percent()
    {
        var t = new ViewportTransform();
        var cursor = new Point2D(50, 50);

        t.ZoomAroundCursor(cursor, 0.001);
        Assert.That(t.Scale, Is.EqualTo(ViewportTransform.MinScale));

        t.ZoomAroundCursor(cursor, 10000.0);
        Assert.That(t.Scale, Is.EqualTo(ViewportTransform.MaxScale));
    }

    [Test]
    public void FitToViewportAndCenterAt100_CenterImageProperly()
    {
        var t = new ViewportTransform();
        t.FitToViewport(viewportWidth: 1000, viewportHeight: 500, imageWidth: 250, imageHeight: 250);

        Assert.That(t.Scale, Is.EqualTo(2.0).Within(1e-9));
        Assert.That(t.OffsetX, Is.EqualTo(250.0).Within(1e-9));
        Assert.That(t.OffsetY, Is.EqualTo(0.0).Within(1e-9));

        t.CenterAt100Percent(1000, 500, 250, 250);
        Assert.That(t.Scale, Is.EqualTo(1.0).Within(1e-9));
        Assert.That(t.OffsetX, Is.EqualTo(375.0).Within(1e-9));
        Assert.That(t.OffsetY, Is.EqualTo(125.0).Within(1e-9));
    }
}
