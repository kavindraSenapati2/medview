using MedView.Core.Geometry;

namespace MedView.Core.Annotations;

public sealed class LineMeasurement : AnnotationBase
{
    private Point2D _start;
    private Point2D _end;
    private string _label = string.Empty;

    public Point2D Start
    {
        get => _start;
        set
        {
            if (SetProperty(ref _start, value))
            {
                OnPropertyChanged(nameof(MidpointX));
                OnPropertyChanged(nameof(MidpointY));
            }
        }
    }

    public Point2D End
    {
        get => _end;
        set
        {
            if (SetProperty(ref _end, value))
            {
                OnPropertyChanged(nameof(MidpointX));
                OnPropertyChanged(nameof(MidpointY));
            }
        }
    }

    public string Label
    {
        get => _label;
        set => SetProperty(ref _label, value);
    }

    public double MidpointX => (_start.X + _end.X) / 2.0 + 4.0;

    public double MidpointY => (_start.Y + _end.Y) / 2.0 - 16.0;

    public override void Translate(double dx, double dy)
    {
        Start = new Point2D(Start.X + dx, Start.Y + dy);
        End = new Point2D(End.X + dx, End.Y + dy);
    }

    public override bool HitTest(Point2D imagePoint, double tolerancePx) =>
        DistanceToSegment(imagePoint, Start, End) <= tolerancePx;
}

public sealed class TextAnnotation : AnnotationBase
{
    private Point2D _position;
    private string _text = string.Empty;

    public Point2D Position
    {
        get => _position;
        set => SetProperty(ref _position, value);
    }

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public override void Translate(double dx, double dy)
    {
        Position = new Point2D(Position.X + dx, Position.Y + dy);
    }

    public override bool HitTest(Point2D imagePoint, double tolerancePx)
    {
        double approxWidth = Math.Max(30.0, Text.Length * 7.5);
        double approxHeight = 18.0;
        return imagePoint.X >= Position.X - tolerancePx &&
               imagePoint.X <= Position.X + approxWidth + tolerancePx &&
               imagePoint.Y >= Position.Y - tolerancePx &&
               imagePoint.Y <= Position.Y + approxHeight + tolerancePx;
    }
}
