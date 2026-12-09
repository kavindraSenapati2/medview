using System.Buffers.Binary;
using FellowOakDicom;
using FellowOakDicom.Imaging;

namespace MedView.Core.Dicom;

/// <summary>
/// Loads uncompressed DICOM files via fo-dicom and converts raw frame 0 pixel data
/// to rescaled double values while enforcing friendly error messages.
/// </summary>
public static class DicomImageLoader
{
    public static DicomImageData Load(string filePath) =>
        LoadAsync(filePath).GetAwaiter().GetResult();

    public static async Task<DicomImageData> LoadAsync(string filePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            throw new DicomLoadException($"File not found: '{Path.GetFileName(filePath ?? string.Empty)}'.");

        DicomFile dicomFile;
        try
        {
            dicomFile = await DicomFile.OpenAsync(filePath).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new DicomLoadException(
                $"'{Path.GetFileName(filePath)}' is not a valid DICOM file: {ex.Message}",
                ex);
        }

        ct.ThrowIfCancellationRequested();
        DicomDataset ds = dicomFile.Dataset;

        if (ds.InternalTransferSyntax.IsEncapsulated)
        {
            throw new DicomLoadException(
                $"Compressed DICOM format ({ds.InternalTransferSyntax.UID.Name}) is not supported in this build. Please open an uncompressed DICOM file.");
        }

        if (!ds.Contains(DicomTag.PixelData))
            throw new DicomLoadException($"'{Path.GetFileName(filePath)}' contains no image pixel data.");

        int rows = ds.GetSingleValueOrDefault(DicomTag.Rows, 0);
        int cols = ds.GetSingleValueOrDefault(DicomTag.Columns, 0);
        if (rows <= 0 || cols <= 0)
            throw new DicomLoadException("DICOM file has invalid image dimensions.");

        int bitsAllocated = ds.GetSingleValueOrDefault(DicomTag.BitsAllocated, 16);
        int bitsStored = ds.GetSingleValueOrDefault(DicomTag.BitsStored, bitsAllocated);
        bool isSigned = ds.GetSingleValueOrDefault(DicomTag.PixelRepresentation, 0) == 1;
        int samplesPerPixel = ds.GetSingleValueOrDefault(DicomTag.SamplesPerPixel, 1);
        if (samplesPerPixel != 1)
        {
            throw new DicomLoadException(
                $"Only single-channel grayscale DICOM images are supported (SamplesPerPixel = {samplesPerPixel}).");
        }

        string photometric = ds.GetSingleValueOrDefault(DicomTag.PhotometricInterpretation, "MONOCHROME2").Trim();
        string modality = ds.GetSingleValueOrDefault(DicomTag.Modality, "UNKNOWN").Trim();
        string sopUid = ds.GetSingleValueOrDefault(DicomTag.SOPInstanceUID, string.Empty);

        double slope = ds.GetSingleValueOrDefault(DicomTag.RescaleSlope, 1.0);
        if (!double.IsFinite(slope) || slope == 0.0)
            slope = 1.0;
        double intercept = ds.GetSingleValueOrDefault(DicomTag.RescaleIntercept, 0.0);
        if (!double.IsFinite(intercept))
            intercept = 0.0;

        byte[] frameBytes;
        int frameCount;
        try
        {
            DicomPixelData pixelData = DicomPixelData.Create(ds, false);
            frameCount = Math.Max(1, pixelData.NumberOfFrames);
            frameBytes = pixelData.GetFrame(0).Data;
        }
        catch (Exception ex)
        {
            throw new DicomLoadException($"Could not read pixel buffer: {ex.Message}", ex);
        }

        bool isBigEndian = ds.InternalTransferSyntax == DicomTransferSyntax.ExplicitVRBigEndian;
        double[] rescaled = DecodeAndRescale(
            frameBytes,
            rows * cols,
            bitsAllocated,
            bitsStored,
            isSigned,
            isBigEndian,
            slope,
            intercept);

        var (hasFileWin, winCenter, winWidth) = ResolveWindow(ds, modality, rescaled);
        var (rowSpacing, colSpacing) = ReadPixelSpacing(ds);

        // Kept strictly in memory for optional viewer display; excluded from exports.
        string? patientName = ds.TryGetString(DicomTag.PatientName, out string pn) ? pn : null;
        string? patientDisplay = string.IsNullOrWhiteSpace(patientName)
            ? null
            : $"{patientName} (in-memory only, never exported)";

        return new DicomImageData
        {
            SourceFileName = Path.GetFileName(filePath),
            SopInstanceUid = sopUid,
            Modality = string.IsNullOrWhiteSpace(modality) ? "UNKNOWN" : modality,
            Rows = rows,
            Columns = cols,
            BitsAllocated = bitsAllocated,
            BitsStored = bitsStored,
            IsSigned = isSigned,
            PhotometricInterpretation = string.IsNullOrWhiteSpace(photometric) ? "MONOCHROME2" : photometric,
            RescaleSlope = slope,
            RescaleIntercept = intercept,
            DefaultWindowCenter = winCenter,
            DefaultWindowWidth = winWidth,
            HasFileWindow = hasFileWin,
            RowSpacingMm = rowSpacing,
            ColumnSpacingMm = colSpacing,
            FrameCount = frameCount,
            RescaledValues = rescaled,
            InMemoryPatientDisplay = patientDisplay,
        };
    }

    private static double[] DecodeAndRescale(
        byte[] bytes,
        int pixelCount,
        int bitsAllocated,
        int bitsStored,
        bool isSigned,
        bool isBigEndian,
        double slope,
        double intercept)
    {
        var output = new double[pixelCount];

        if (bitsAllocated == 8)
        {
            if (bytes.Length < pixelCount)
                throw new DicomLoadException("DICOM pixel buffer is shorter than expected.");
            for (int i = 0; i < pixelCount; i++)
            {
                double raw = isSigned ? (sbyte)bytes[i] : bytes[i];
                output[i] = raw * slope + intercept;
            }
            return output;
        }

        if (bitsAllocated == 16)
        {
            if (bytes.Length < pixelCount * 2)
                throw new DicomLoadException("DICOM pixel buffer is shorter than expected.");

            int validBits = Math.Clamp(bitsStored, 1, 16);
            int mask = validBits == 16 ? 0xFFFF : (1 << validBits) - 1;
            int signBit = 1 << (validBits - 1);

            for (int i = 0; i < pixelCount; i++)
            {
                ReadOnlySpan<byte> slice = bytes.AsSpan(i * 2, 2);
                ushort rawBits = isBigEndian
                    ? BinaryPrimitives.ReadUInt16BigEndian(slice)
                    : BinaryPrimitives.ReadUInt16LittleEndian(slice);
                int masked = rawBits & mask;
                if (isSigned && (masked & signBit) != 0)
                    masked |= ~mask;

                output[i] = masked * slope + intercept;
            }
            return output;
        }

        throw new DicomLoadException($"Unsupported BitsAllocated ({bitsAllocated}); only 8-bit and 16-bit grayscale images are supported.");
    }

    private static (bool HasFileWindow, double Center, double Width) ResolveWindow(
        DicomDataset ds,
        string modality,
        double[] rescaled)
    {
        if (ds.TryGetValues(DicomTag.WindowCenter, out double[] centers) &&
            ds.TryGetValues(DicomTag.WindowWidth, out double[] widths) &&
            centers.Length > 0 && widths.Length > 0 &&
            double.IsFinite(centers[0]) && double.IsFinite(widths[0]) && widths[0] >= 1.0)
        {
            return (true, centers[0], widths[0]);
        }

        if (string.Equals(modality, "CT", StringComparison.OrdinalIgnoreCase))
            return (false, 40.0, 400.0);

        double min = double.PositiveInfinity;
        double max = double.NegativeInfinity;
        foreach (double v in rescaled)
        {
            if (v < min) min = v;
            if (v > max) max = v;
        }

        if (!double.IsFinite(min) || !double.IsFinite(max) || max <= min)
            return (false, 128.0, 256.0);

        double width = Math.Max(1.0, max - min);
        double center = min + width / 2.0;
        return (false, center, width);
    }

    private static (double? Row, double? Col) ReadPixelSpacing(DicomDataset ds)
    {
        if (!ds.TryGetValues(DicomTag.PixelSpacing, out double[] spacing) || spacing.Length < 2)
            return (null, null);
        if (spacing[0] <= 0 || spacing[1] <= 0 || !double.IsFinite(spacing[0]) || !double.IsFinite(spacing[1]))
            return (null, null);
        return (spacing[0], spacing[1]);
    }
}
