using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using MedView.Core.Geometry;

namespace MedView.Core.Annotations;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(RectangleAnnotation), "rectangle")]
[JsonDerivedType(typeof(EllipseAnnotation), "ellipse")]
[JsonDerivedType(typeof(FreehandAnnotation), "freehand")]
[JsonDerivedType(typeof(LineMeasurement), "line")]
[JsonDerivedType(typeof(TextAnnotation), "text")]
public abstract class AnnotationBase : INotifyPropertyChanged
{
    private bool _isSelected;

    public Guid Id { get; init; } = Guid.NewGuid();

    [JsonIgnore]
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public abstract void Translate(double dx, double dy);

    public abstract bool HitTest(Point2D imagePoint, double tolerancePx);

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected static double DistanceToSegment(Point2D p, Point2D a, Point2D b)
    {
        double vx = b.X - a.X;
        double vy = b.Y - a.Y;
        double lenSq = vx * vx + vy * vy;
        if (lenSq <= 1e-12)
            return Point2D.Distance(p, a);

        double t = Math.Clamp(((p.X - a.X) * vx + (p.Y - a.Y) * vy) / lenSq, 0.0, 1.0);
        var proj = new Point2D(a.X + t * vx, a.Y + t * vy);
        return Point2D.Distance(p, proj);
    }
}
