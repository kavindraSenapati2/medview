namespace MedView.Core.Geometry;

/// <summary>
/// Framework-independent 2-D coordinate pair used for image-pixel and screen points.
/// </summary>
public readonly record struct Point2D(double X, double Y)
{
    public static double Distance(Point2D a, Point2D b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
