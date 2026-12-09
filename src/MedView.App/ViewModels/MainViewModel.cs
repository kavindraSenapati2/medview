using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MedView.App.Services;
using MedView.Core.Dicom;
using MedView.Core.Imaging;

namespace MedView.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IDicomFileService _dicomService;
    private readonly IDialogService _dialogs;

    private DicomImageData? _imageData;
    private byte[] _pixelBuffer = [];
    private bool _suppressRender;

    [ObservableProperty]
    private WriteableBitmap? _displayBitmap;

    [ObservableProperty]
    private double _windowCenter = 40.0;

    [ObservableProperty]
    private double _windowWidth = 400.0;

    [ObservableProperty]
    private bool _invertDisplay;

    [ObservableProperty]
    private string _sourceFileName = "No scan loaded";

    [ObservableProperty]
    private string _modalityText = "--";

    [ObservableProperty]
    private string _dimensionsText = "--";

    [ObservableProperty]
    private string _pixelSpacingText = "--";

    [ObservableProperty]
    private string _windowInfoText = "--";

    [ObservableProperty]
    private string _photometricText = "--";

    [ObservableProperty]
    private string _patientNoticeText = "None loaded";

    [ObservableProperty]
    private string _statusText = "Ready — Learning project, not for diagnosis";

    [ObservableProperty]
    private bool _hasImage;

    public string DisclaimerText => "Learning project, not for diagnosis";

    public DicomImageData? LoadedImage => _imageData;

    public byte[] CurrentPixelBuffer => _pixelBuffer;

    public MainViewModel(IDicomFileService? dicomService = null, IDialogService? dialogs = null)
    {
        _dicomService = dicomService ?? new DefaultDicomFileService();
        _dialogs = dialogs ?? new WpfDialogService();
    }

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        string? path = _dialogs.PickOpenFile("Open DICOM Scan", "DICOM Files (*.dcm)|*.dcm|All Files (*.*)|*.*");
        if (!string.IsNullOrWhiteSpace(path))
            await LoadFileAsync(path);
    }

    public async Task<bool> LoadFileAsync(string path)
    {
        try
        {
            DicomImageData data = await _dicomService.LoadAsync(path);
            ApplyLoadedImage(data);
            return true;
        }
        catch (Exception ex)
        {
            _dialogs.ShowWarning("Could Not Open DICOM", ex.Message);
            StatusText = $"Load failed: {ex.Message}";
            return false;
        }
    }

    private void ApplyLoadedImage(DicomImageData data)
    {
        _imageData = data;
        _pixelBuffer = new byte[data.Rows * data.Columns];

        // Allocate WriteableBitmap once per loaded image; W/L updates overwrite pixels in place.
        DisplayBitmap = new WriteableBitmap(
            data.Columns,
            data.Rows,
            96,
            96,
            PixelFormats.Gray8,
            null);

        _suppressRender = true;
        WindowCenter = data.DefaultWindowCenter;
        WindowWidth = Math.Max(1.0, data.DefaultWindowWidth);
        InvertDisplay = data.IsMonochrome1;
        _suppressRender = false;

        SourceFileName = data.SourceFileName;
        ModalityText = data.Modality;
        DimensionsText = $"{data.Columns} x {data.Rows} px ({data.BitsStored}-bit {(data.IsSigned ? "signed" : "unsigned")})";
        PixelSpacingText = data.HasPixelSpacing
            ? $"{data.RowSpacingMm:0.###} x {data.ColumnSpacingMm:0.###} mm"
            : "Uncalibrated (missing)";
        PhotometricText = data.PhotometricInterpretation;
        PatientNoticeText = data.InMemoryPatientDisplay ?? "De-identified / absent";
        HasImage = true;

        RenderPixelsInPlace();
        StatusText = $"Loaded {data.SourceFileName} ({data.Modality}, {data.Columns}x{data.Rows}) — {DisclaimerText}";
    }

    public void RenderPixelsInPlace()
    {
        if (_suppressRender || _imageData is null || DisplayBitmap is null)
            return;

        double width = Math.Max(1.0, WindowWidth);
        WindowLevelEngine.Apply(
            _imageData.RescaledValues,
            _pixelBuffer,
            WindowCenter,
            width,
            InvertDisplay);

        DisplayBitmap.WritePixels(
            new Int32Rect(0, 0, _imageData.Columns, _imageData.Rows),
            _pixelBuffer,
            _imageData.Columns,
            0);

        WindowInfoText = $"C: {WindowCenter:0.#} / W: {width:0.#}{(InvertDisplay ? " (Inv)" : string.Empty)}";
    }

    partial void OnWindowCenterChanged(double value) => RenderPixelsInPlace();

    partial void OnWindowWidthChanged(double value) => RenderPixelsInPlace();

    partial void OnInvertDisplayChanged(bool value) => RenderPixelsInPlace();
}
