namespace MedView.Core.Geometry;

/// <summary>
/// Manages uniform zoom and translation between screen coordinates and image-pixel coordinates.
/// </summary>
public sealed class ViewportTransform
{
    public const double MinScale = 0.10;  // 10%
    public const double MaxScale = 32.0;  // 3200%

    public double Scale { get; private set; } = 1.0;

    public double OffsetX { get; private set; }

    public double OffsetY { get; private set; }

    public void Set(double scale, double offsetX, double offsetY)
    {
        Scale = Math.Clamp(scale, MinScale, MaxScale);
        OffsetX = offsetX;
        OffsetY = offsetY;
    }

    public Point2D ScreenToImage(Point2D screen) =>
        new((screen.X - OffsetX) / Scale, (screen.Y - OffsetY) / Scale);

    public Point2D ImageToScreen(Point2D image) =>
        new(image.X * Scale + OffsetX, image.Y * Scale + OffsetY);

    /// <summary>
    /// Zooms by zoomFactor while keeping the image point under cursorScreen fixed.
    /// </summary>
    public void ZoomAroundCursor(Point2D cursorScreen, double zoomFactor)
    {
        if (!double.IsFinite(zoomFactor) || zoomFactor <= 0)
            return;

        double oldScale = Scale;
        double newScale = Math.Clamp(oldScale * zoomFactor, MinScale, MaxScale);
        double ratio = newScale / oldScale;

        OffsetX = cursorScreen.X - (cursorScreen.X - OffsetX) * ratio;
        OffsetY = cursorScreen.Y - (cursorScreen.Y - OffsetY) * ratio;
        Scale = newScale;
    }

    public void PanBy(double deltaScreenX, double deltaScreenY)
    {
        OffsetX += deltaScreenX;
        OffsetY += deltaScreenY;
    }

    public void FitToViewport(double viewportWidth, double viewportHeight, double imageWidth, double imageHeight)
    {
        if (viewportWidth <= 0 || viewportHeight <= 0 || imageWidth <= 0 || imageHeight <= 0)
        {
            Scale = 1.0;
            OffsetX = 0;
            OffsetY = 0;
            return;
        }

        double scaleX = viewportWidth / imageWidth;
        double scaleY = viewportHeight / imageHeight;
        double fitScale = Math.Clamp(Math.Min(scaleX, scaleY), MinScale, MaxScale);

        Scale = fitScale;
        OffsetX = (viewportWidth - imageWidth * fitScale) / 2.0;
        OffsetY = (viewportHeight - imageHeight * fitScale) / 2.0;
    }

    public void CenterAt100Percent(double viewportWidth, double viewportHeight, double imageWidth, double imageHeight)
    {
        Scale = 1.0;
        OffsetX = (viewportWidth - imageWidth) / 2.0;
        OffsetY = (viewportHeight - imageHeight) / 2.0;
    }
}
