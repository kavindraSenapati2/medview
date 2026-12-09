using MedView.Core.Dicom;

namespace MedView.App.Services;

public interface IDicomFileService
{
    Task<DicomImageData> LoadAsync(string filePath, CancellationToken cancellationToken = default);
}

public sealed class DefaultDicomFileService : IDicomFileService
{
    public Task<DicomImageData> LoadAsync(string filePath, CancellationToken cancellationToken = default) =>
        DicomImageLoader.LoadAsync(filePath, cancellationToken);
}
