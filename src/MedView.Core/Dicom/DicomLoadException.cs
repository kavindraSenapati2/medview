namespace MedView.Core.Dicom;

/// <summary>
/// Friendly exception raised when a DICOM file is missing, invalid, compressed, or lacks pixel data.
/// </summary>
public sealed class DicomLoadException : Exception
{
    public DicomLoadException(string message) : base(message) { }

    public DicomLoadException(string message, Exception innerException)
        : base(message, innerException) { }
}
