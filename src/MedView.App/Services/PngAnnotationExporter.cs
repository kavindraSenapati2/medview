using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MedView.Core.Annotations;

namespace MedView.App.Services;

public interface IImageExporter
{
    void ExportAnnotatedPng(
        string pngPath,
        byte[] grayscalePixels,
        int width,
        int height,
        IReadOnlyList<AnnotationBase> annotations);
}

/// <summary>
/// Renders the grayscale image and vector annotations at exact native image resolution (width x height)
/// using DrawingVisual + RenderTargetBitmap + PngBitmapEncoder (independent of zoom or DPI).
/// </summary>
public sealed class PngAnnotationExporter : IImageExporter
{
    public void ExportAnnotatedPng(
        string pngPath,
        byte[] grayscalePixels,
        int width,
        int height,
        IReadOnlyList<AnnotationBase> annotations)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Image dimensions must be positive.");
        if (grayscalePixels.Length < width * height)
            throw new ArgumentException("Pixel buffer is smaller than width * height.", nameof(grayscalePixels));

        BitmapSource baseImage = BitmapSource.Create(
            width,
            height,
            96,
            96,
            PixelFormats.Gray8,
            null,
            grayscalePixels,
            width);
        baseImage.Freeze();

        var visual = new DrawingVisual();
        using (DrawingContext dc = visual.RenderOpen())
        {
            dc.DrawImage(baseImage, new Rect(0, 0, width, height));

            var strokeBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            strokeBrush.Freeze();
            var fillBrush = new SolidColorBrush(Color.FromArgb(40, 56, 189, 248));
            fillBrush.Freeze();
            var pen = new Pen(strokeBrush, 2.0);
            pen.Freeze();

            var labelBg = new SolidColorBrush(Color.FromArgb(200, 17, 24, 39));
            labelBg.Freeze();
            var labelFg = new SolidColorBrush(Color.FromRgb(254, 240, 138));
            labelFg.Freeze();
            var textFg = Brushes.White;
            var typeface = new Typeface("Segoe UI");

            foreach (AnnotationBase item in annotations)
            {
                switch (item)
                {
                    case RectangleAnnotation rect:
                        dc.DrawRectangle(fillBrush, pen, new Rect(rect.X, rect.Y, rect.Width, rect.Height));
                        break;

                    case EllipseAnnotation ellipse:
                        double rx = ellipse.Width / 2.0;
                        double ry = ellipse.Height / 2.0;
                        dc.DrawEllipse(fillBrush, pen, new Point(ellipse.X + rx, ellipse.Y + ry), rx, ry);
                        break;

                    case FreehandAnnotation freehand when freehand.Points.Count >= 2:
                        var geo = new StreamGeometry();
                        using (StreamGeometryContext ctx = geo.Open())
                        {
                            ctx.BeginFigure(new Point(freehand.Points[0].X, freehand.Points[0].Y), false, false);
                            for (int i = 1; i < freehand.Points.Count; i++)
                                ctx.LineTo(new Point(freehand.Points[i].X, freehand.Points[i].Y), true, true);
                        }
                        geo.Freeze();
                        dc.DrawGeometry(null, pen, geo);
                        break;

                    case LineMeasurement line:
                        dc.DrawLine(
                            pen,
                            new Point(line.Start.X, line.Start.Y),
                            new Point(line.End.X, line.End.Y));
                        DrawTextBox(dc, line.Label, new Point(line.MidpointX, line.MidpointY), typeface, labelBg, labelFg);
                        break;

                    case TextAnnotation note:
                        DrawTextBox(dc, note.Text, new Point(note.Position.X, note.Position.Y), typeface, labelBg, textFg);
                        break;
                }
            }
        }

        var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));

        string? dir = Path.GetDirectoryName(pngPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        using var fs = new FileStream(pngPath, FileMode.Create, FileAccess.Write, FileShare.None);
        encoder.Save(fs);
    }

    private static void DrawTextBox(
        DrawingContext dc,
        string text,
        Point topLeft,
        Typeface typeface,
        Brush bg,
        Brush fg)
    {
        if (string.IsNullOrEmpty(text))
            return;
        var ft = new FormattedText(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            typeface,
            12.0,
            fg,
            pixelsPerDip: 1.0);
        var box = new Rect(topLeft.X - 2, topLeft.Y - 1, ft.Width + 6, ft.Height + 2);
        dc.DrawRoundedRectangle(bg, null, box, 2, 2);
        dc.DrawText(ft, new Point(topLeft.X + 1, topLeft.Y));
    }
}
