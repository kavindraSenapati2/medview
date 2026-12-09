using System.Globalization;

namespace MedView.Core.Geometry;

public sealed record DistanceResult(
    double PixelDistance,
    double? Millimeters,
    bool IsCalibrated,
    string FormattedLabel);

/// <summary>
/// Computes calibrated millimeter distances using DICOM PixelSpacing [rowSpacing, columnSpacing]
/// with graceful uncalibrated pixel fallback when spacing is absent.
/// </summary>
public static class DistanceCalculator
{
    public static DistanceResult MeasureDistance(
        Point2D start,
        Point2D end,
        double? rowSpacingMm,
        double? columnSpacingMm)
    {
        double dx = end.X - start.X;
        double dy = end.Y - start.Y;
        double pxDist = Math.Sqrt(dx * dx + dy * dy);

        bool calibrated =
            rowSpacingMm.HasValue && columnSpacingMm.HasValue &&
            rowSpacingMm.Value > 0 && columnSpacingMm.Value > 0 &&
            double.IsFinite(rowSpacingMm.Value) && double.IsFinite(columnSpacingMm.Value);

        if (!calibrated)
        {
            string pxLabel = string.Format(CultureInfo.InvariantCulture, "{0:0.0} px (uncalibrated)", pxDist);
            return new DistanceResult(pxDist, null, false, pxLabel);
        }

        double dxMm = dx * columnSpacingMm!.Value;
        double dyMm = dy * rowSpacingMm!.Value;
        double mmDist = Math.Sqrt(dxMm * dxMm + dyMm * dyMm);
        string mmLabel = string.Format(CultureInfo.InvariantCulture, "{0:0.0} mm", mmDist);
        return new DistanceResult(pxDist, mmDist, true, mmLabel);
    }
}
