using MedView.Core.Geometry;

namespace MedView.Core.Annotations;

public abstract class RectangularAnnotationBase : AnnotationBase
{
    private double _x;
    private double _y;
    private double _width;
    private double _height;

    public double X { get => _x; set => SetProperty(ref _x, value); }
    public double Y { get => _y; set => SetProperty(ref _y, value); }
    public double Width { get => _width; set => SetProperty(ref _width, Math.Max(0, value)); }
    public double Height { get => _height; set => SetProperty(ref _height, Math.Max(0, value)); }

    public void SetBounds(Point2D a, Point2D b)
    {
        X = Math.Min(a.X, b.X);
        Y = Math.Min(a.Y, b.Y);
        Width = Math.Abs(b.X - a.X);
        Height = Math.Abs(b.Y - a.Y);
    }

    public override void Translate(double dx, double dy)
    {
        X += dx;
        Y += dy;
    }
}

public sealed class RectangleAnnotation : RectangularAnnotationBase
{
    public override bool HitTest(Point2D imagePoint, double tolerancePx)
    {
        return imagePoint.X >= X - tolerancePx &&
               imagePoint.X <= X + Width + tolerancePx &&
               imagePoint.Y >= Y - tolerancePx &&
               imagePoint.Y <= Y + Height + tolerancePx;
    }
}

public sealed class EllipseAnnotation : RectangularAnnotationBase
{
    public override bool HitTest(Point2D imagePoint, double tolerancePx)
    {
        double rx = Math.Max(1.0, Width / 2.0) + tolerancePx;
        double ry = Math.Max(1.0, Height / 2.0) + tolerancePx;
        double cx = X + Width / 2.0;
        double cy = Y + Height / 2.0;
        double nx = (imagePoint.X - cx) / rx;
        double ny = (imagePoint.Y - cy) / ry;
        return nx * nx + ny * ny <= 1.0;
    }
}
