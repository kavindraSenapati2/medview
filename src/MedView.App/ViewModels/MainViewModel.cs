using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MedView.App.Services;
using MedView.Core.Dicom;
using MedView.Core.Geometry;
using MedView.Core.Imaging;

namespace MedView.App.ViewModels;

public enum ViewerTool
{
    Pan,
    Select,
    Rectangle,
    Ellipse,
    Freehand,
    Line,
    Text,
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IDicomFileService _dicomService;
    private readonly IDialogService _dialogs;
    private readonly ViewportTransform _transform = new();

    private DicomImageData? _imageData;
    private byte[] _pixelBuffer = [];
    private bool _suppressRender;
    private double _viewportWidth = 800;
    private double _viewportHeight = 600;
    private bool _isPanning;
    private bool _isWindowLevelDragging;
    private Point2D _lastScreenPoint;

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

    [ObservableProperty]
    private double _zoomScale = 1.0;

    [ObservableProperty]
    private double _panX;

    [ObservableProperty]
    private double _panY;

    [ObservableProperty]
    private double _imageWidth = 512;

    [ObservableProperty]
    private double _imageHeight = 512;

    [ObservableProperty]
    private string _zoomPercentText = "100%";

    [ObservableProperty]
    private string _cursorReadoutText = "--";

    [ObservableProperty]
    private ViewerTool _activeTool = ViewerTool.Pan;

    [ObservableProperty]
    private WindowLevelPreset? _selectedPreset;

    public IReadOnlyList<WindowLevelPreset> Presets { get; } = WindowLevelPresets.CreateDefaults();

    public bool IsPanToolActive
    {
        get => ActiveTool == ViewerTool.Pan;
        set { if (value) ActiveTool = ViewerTool.Pan; }
    }

    public string DisclaimerText => "Learning project, not for diagnosis";

    public ViewportTransform Transform => _transform;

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
        SelectedPreset = null;
        _suppressRender = false;

        ImageWidth = data.Columns;
        ImageHeight = data.Rows;
        SourceFileName = data.SourceFileName;
        ModalityText = data.Modality;
        DimensionsText = $"{data.Columns} x {data.Rows} px ({data.BitsStored}-bit {(data.IsSigned ? "signed" : "unsigned")})";
        PixelSpacingText = data.HasPixelSpacing
            ? $"{data.RowSpacingMm:0.###} x {data.ColumnSpacingMm:0.###} mm"
            : "Uncalibrated (missing)";
        PhotometricText = data.PhotometricInterpretation;
        PatientNoticeText = data.InMemoryPatientDisplay ?? "De-identified / absent";
        HasImage = true;

        FitToWindow();
        RenderPixelsInPlace();
        StatusText = $"Loaded {data.SourceFileName} ({data.Modality}, {data.Columns}x{data.Rows}) — {DisclaimerText}";
    }

    public void UpdateViewportSize(double width, double height)
    {
        if (width <= 0 || height <= 0)
            return;
        _viewportWidth = width;
        _viewportHeight = height;
    }

    [RelayCommand]
    private void FitToWindow()
    {
        if (_imageData is null)
            return;
        _transform.FitToViewport(_viewportWidth, _viewportHeight, _imageData.Columns, _imageData.Rows);
        SyncTransformProperties();
    }

    [RelayCommand]
    private void Zoom100()
    {
        if (_imageData is null)
            return;
        _transform.CenterAt100Percent(_viewportWidth, _viewportHeight, _imageData.Columns, _imageData.Rows);
        SyncTransformProperties();
    }

    [RelayCommand]
    private void ResetView()
    {
        if (_imageData is null)
            return;
        FitToWindow();
    }

    [RelayCommand]
    private void ResetWindowLevel()
    {
        if (_imageData is null)
            return;
        _suppressRender = true;
        WindowCenter = _imageData.DefaultWindowCenter;
        WindowWidth = Math.Max(1.0, _imageData.DefaultWindowWidth);
        InvertDisplay = _imageData.IsMonochrome1;
        SelectedPreset = null;
        _suppressRender = false;
        RenderPixelsInPlace();
    }

    partial void OnSelectedPresetChanged(WindowLevelPreset? value)
    {
        if (value is null || !HasImage)
            return;
        _suppressRender = true;
        WindowCenter = value.Center;
        WindowWidth = Math.Max(1.0, value.Width);
        _suppressRender = false;
        RenderPixelsInPlace();
    }

    public void HandleMouseWheel(Point2D screenPos, int wheelDelta)
    {
        if (!HasImage || wheelDelta == 0)
            return;
        double factor = wheelDelta > 0 ? 1.15 : 1.0 / 1.15;
        _transform.ZoomAroundCursor(screenPos, factor);
        SyncTransformProperties();
    }

    public void HandlePointerDown(Point2D screenPos, bool leftButton, bool middleButton, bool rightButton)
    {
        if (!HasImage)
            return;
        _lastScreenPoint = screenPos;
        if (middleButton || (leftButton && ActiveTool == ViewerTool.Pan))
        {
            _isPanning = true;
        }
        else if (rightButton)
        {
            _isWindowLevelDragging = true;
        }
    }

    public void HandlePointerMove(Point2D screenPos, bool leftButton, bool middleButton, bool rightButton)
    {
        if (!HasImage)
            return;

        UpdateCursorReadout(screenPos);
        double dx = screenPos.X - _lastScreenPoint.X;
        double dy = screenPos.Y - _lastScreenPoint.Y;

        if (_isPanning && (middleButton || leftButton))
        {
            _transform.PanBy(dx, dy);
            _lastScreenPoint = screenPos;
            SyncTransformProperties();
        }
        else if (_isWindowLevelDragging && rightButton)
        {
            double stepScale = Math.Max(1.0, WindowWidth / 250.0);
            _suppressRender = true;
            WindowWidth = Math.Max(1.0, Math.Round(WindowWidth + dx * stepScale, 1));
            WindowCenter = Math.Round(WindowCenter + dy * stepScale, 1);
            SelectedPreset = null;
            _suppressRender = false;
            _lastScreenPoint = screenPos;
            RenderPixelsInPlace();
        }
    }

    public void HandlePointerUp()
    {
        _isPanning = false;
        _isWindowLevelDragging = false;
    }

    private void SyncTransformProperties()
    {
        ZoomScale = _transform.Scale;
        PanX = _transform.OffsetX;
        PanY = _transform.OffsetY;
        ZoomPercentText = $"{_transform.Scale * 100.0:0}%";
    }

    private void UpdateCursorReadout(Point2D screenPos)
    {
        if (_imageData is null)
            return;
        Point2D img = _transform.ScreenToImage(screenPos);
        int ix = (int)Math.Floor(img.X);
        int iy = (int)Math.Floor(img.Y);
        if (ix >= 0 && ix < _imageData.Columns && iy >= 0 && iy < _imageData.Rows)
        {
            double val = _imageData.RescaledValues[iy * _imageData.Columns + ix];
            CursorReadoutText = $"({ix}, {iy}) = {val:0.#}";
        }
        else
        {
            CursorReadoutText = "--";
        }
    }

    partial void OnActiveToolChanged(ViewerTool value) => OnPropertyChanged(nameof(IsPanToolActive));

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
