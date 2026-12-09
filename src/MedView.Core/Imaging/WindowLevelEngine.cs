using System.Runtime.CompilerServices;

namespace MedView.Core.Imaging;

/// <summary>
/// Pure DICOM PS3.3 Section C.11.2.1.2 linear window/level transformation.
/// </summary>
public static class WindowLevelEngine
{
    public static byte MapValue(double value, double center, double width, bool invert = false)
    {
        ValidateParameters(center, width);
        double cMinusHalf = center - 0.5;
        double halfSpan = (width - 1.0) / 2.0;
        return MapCore(value, cMinusHalf, cMinusHalf - halfSpan, cMinusHalf + halfSpan, width - 1.0, invert);
    }

    public static void Apply(
        ReadOnlySpan<double> rescaledValues,
        Span<byte> output8Bit,
        double center,
        double width,
        bool invert = false)
    {
        ValidateParameters(center, width);
        if (output8Bit.Length < rescaledValues.Length)
            throw new ArgumentException("Output buffer is smaller than input pixel array.", nameof(output8Bit));

        double cMinusHalf = center - 0.5;
        double halfSpan = (width - 1.0) / 2.0;
        double lowEdge = cMinusHalf - halfSpan;
        double highEdge = cMinusHalf + halfSpan;
        double denom = width - 1.0;

        for (int i = 0; i < rescaledValues.Length; i++)
            output8Bit[i] = MapCore(rescaledValues[i], cMinusHalf, lowEdge, highEdge, denom, invert);
    }

    public static byte[] Apply(
        ReadOnlySpan<double> rescaledValues,
        double center,
        double width,
        bool invert = false)
    {
        byte[] output = new byte[rescaledValues.Length];
        Apply(rescaledValues, output, center, width, invert);
        return output;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte MapCore(
        double value,
        double cMinusHalf,
        double lowEdge,
        double highEdge,
        double denom,
        bool invert)
    {
        byte y;
        if (value <= lowEdge)
        {
            y = 0;
        }
        else if (value > highEdge)
        {
            y = 255;
        }
        else
        {
            double normalized = (value - cMinusHalf) / denom + 0.5;
            y = (byte)Math.Clamp(Math.Round(normalized * 255.0), 0.0, 255.0);
        }
        return invert ? (byte)(255 - y) : y;
    }

    private static void ValidateParameters(double center, double width)
    {
        if (!double.IsFinite(center))
            throw new ArgumentOutOfRangeException(nameof(center), "Window center must be finite.");
        if (!double.IsFinite(width) || width < 1.0)
            throw new ArgumentOutOfRangeException(nameof(width), "Window width must be at least 1.");
    }
}
