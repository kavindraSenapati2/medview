namespace MedView.Core.Dicom;

/// <summary>
/// Decoded DICOM slice pixels (after RescaleSlope/Intercept) and imaging metadata.
/// Patient fields are kept strictly in memory for UI display and are never exported.
/// </summary>
public sealed class DicomImageData
{
    public required string SourceFileName { get; init; }

    public required string SopInstanceUid { get; init; }

    public required string Modality { get; init; }

    public required int Rows { get; init; }

    public required int Columns { get; init; }

    public required int BitsAllocated { get; init; }

    public required int BitsStored { get; init; }

    public required bool IsSigned { get; init; }

    public required string PhotometricInterpretation { get; init; }

    public bool IsMonochrome1 =>
        string.Equals(PhotometricInterpretation, "MONOCHROME1", StringComparison.OrdinalIgnoreCase);

    public required double RescaleSlope { get; init; }

    public required double RescaleIntercept { get; init; }

    public required double DefaultWindowCenter { get; init; }

    public required double DefaultWindowWidth { get; init; }

    public required bool HasFileWindow { get; init; }

    public double? RowSpacingMm { get; init; }

    public double? ColumnSpacingMm { get; init; }

    public bool HasPixelSpacing => RowSpacingMm.HasValue && ColumnSpacingMm.HasValue;

    public required int FrameCount { get; init; }

    public required double[] RescaledValues { get; init; }

    /// <summary>
    /// In-memory display-only patient label; intentionally excluded from exports.
    /// </summary>
    public string? InMemoryPatientDisplay { get; init; }
}
