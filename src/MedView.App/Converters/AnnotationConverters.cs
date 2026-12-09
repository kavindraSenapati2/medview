using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using MedView.Core.Geometry;

namespace MedView.App.Converters;

public sealed class Point2DListToPointCollectionConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var collection = new PointCollection();
        if (value is IEnumerable<Point2D> points)
        {
            foreach (Point2D pt in points)
                collection.Add(new Point(pt.X, pt.Y));
        }
        return collection;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class SelectionToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush SelectedBrush = Freeze(new SolidColorBrush(Colors.Gold));
    private static readonly SolidColorBrush DefaultBrush = Freeze(new SolidColorBrush(Color.FromRgb(56, 189, 248)));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? SelectedBrush : DefaultBrush;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static SolidColorBrush Freeze(SolidColorBrush brush)
    {
        brush.Freeze();
        return brush;
    }
}
