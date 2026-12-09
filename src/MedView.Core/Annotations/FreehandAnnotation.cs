using MedView.Core.Geometry;

namespace MedView.Core.Annotations;

public sealed class FreehandAnnotation : AnnotationBase
{
    private List<Point2D> _points = new();

    public List<Point2D> Points
    {
        get => _points;
        set
        {
            _points = value ?? new List<Point2D>();
            OnPropertyChanged();
        }
    }

    public void AddPoint(Point2D point)
    {
        if (_points.Count == 0 || Point2D.Distance(_points[^1], point) >= 0.75)
        {
            _points.Add(point);
            // Replace snapshot reference? Raising OnPropertyChanged(nameof(Points)) prompts converter refresh.
            OnPropertyChanged(nameof(Points));
        }
    }

    /// <summary>
    /// Applies Ramer-Douglas-Peucker polyline simplification to reduce redundant vertices.
    /// </summary>
    public void Simplify(double epsilon = 1.5)
    {
        if (_points.Count <= 2 || epsilon <= 0)
            return;

        _points = RamerDouglasPeucker(_points, epsilon);
        OnPropertyChanged(nameof(Points));
    }

    public override void Translate(double dx, double dy)
    {
        for (int i = 0; i < _points.Count; i++)
            _points[i] = new Point2D(_points[i].X + dx, _points[i].Y + dy);
        OnPropertyChanged(nameof(Points));
    }

    public override bool HitTest(Point2D imagePoint, double tolerancePx)
    {
        if (_points.Count == 0)
            return false;
        if (_points.Count == 1)
            return Point2D.Distance(imagePoint, _points[0]) <= tolerancePx;

        for (int i = 1; i < _points.Count; i++)
        {
            if (DistanceToSegment(imagePoint, _points[i - 1], _points[i]) <= tolerancePx)
                return true;
        }
        return false;
    }

    private static List<Point2D> RamerDouglasPeucker(IReadOnlyList<Point2D> points, double epsilon)
    {
        if (points.Count < 3)
            return points.ToList();

        int maxIdx = 0;
        double maxDist = 0.0;
        Point2D start = points[0];
        Point2D end = points[^1];

        for (int i = 1; i < points.Count - 1; i++)
        {
            double d = DistanceToSegment(points[i], start, end);
            if (d > maxDist)
            {
                maxDist = d;
                maxIdx = i;
            }
        }

        if (maxDist <= epsilon)
            return [start, end];

        var left = RamerDouglasPeucker(points.Take(maxIdx + 1).ToList(), epsilon);
        var right = RamerDouglasPeucker(points.Skip(maxIdx).ToList(), epsilon);
        left.RemoveAt(left.Count - 1);
        left.AddRange(right);
        return left;
    }
}
