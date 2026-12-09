using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MedView.App.Services;
using MedView.Core.Annotations;
using MedView.Core.Dicom;
using MedView.Core.Geometry;
using MedView.Core.Imaging;
using MedView.Core.Serialization;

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
    private readonly IImageExporter _imageExporter;
    private readonly ViewportTransform _transform = new();

    private DicomImageData? _imageData;
    private byte[] _pixelBuffer = [];
    private bool _suppressRender;
    private double _viewportWidth = 800;
    private double _viewportHeight = 600;
    private bool _isPanning;
    private bool _isWindowLevelDragging;
    private bool _isDrawingAnnotation;
    private bool _isDraggingSelection;
    private AnnotationBase? _activeAnnotation;
    private Point2D _drawStartImagePoint;
    private Point2D _lastImagePoint;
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
    private AnnotationBase? _selectedAnnotation;

    [ObservableProperty]
    private WindowLevelPreset? _selectedPreset;

    public ObservableCollection<AnnotationBase> Annotations { get; } = new();

    public IReadOnlyList<WindowLevelPreset> Presets { get; } = WindowLevelPresets.CreateDefaults();

    public bool IsPanToolActive { get => ActiveTool == ViewerTool.Pan; set { if (value) ActiveTool = ViewerTool.Pan; } }
    public bool IsSelectToolActive { get => ActiveTool == ViewerTool.Select; set { if (value) ActiveTool = ViewerTool.Select; } }
    public bool IsRectangleToolActive { get => ActiveTool == ViewerTool.Rectangle; set { if (value) ActiveTool = ViewerTool.Rectangle; } }
    public bool IsEllipseToolActive { get => ActiveTool == ViewerTool.Ellipse; set { if (value) ActiveTool = ViewerTool.Ellipse; } }
    public bool IsFreehandToolActive { get => ActiveTool == ViewerTool.Freehand; set { if (value) ActiveTool = ViewerTool.Freehand; } }
    public bool IsLineToolActive { get => ActiveTool == ViewerTool.Line; set { if (value) ActiveTool = ViewerTool.Line; } }
    public bool IsTextToolActive { get => ActiveTool == ViewerTool.Text; set { if (value) ActiveTool = ViewerTool.Text; } }

    public string DisclaimerText => "Learning project, not for diagnosis";

    public ViewportTransform Transform => _transform;

    public DicomImageData? LoadedImage => _imageData;

    public byte[] CurrentPixelBuffer => _pixelBuffer;

    public MainViewModel(
        IDicomFileService? dicomService = null,
        IDialogService? dialogs = null,
        IImageExporter? imageExporter = null)
    {
        _dicomService = dicomService ?? new DefaultDicomFileService();
        _dialogs = dialogs ?? new WpfDialogService();
        _imageExporter = imageExporter ?? new PngAnnotationExporter();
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
        Annotations.Clear();
        SelectAnnotation(null);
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

    [RelayCommand]
    private void DeleteSelectedAnnotation()
    {
        if (SelectedAnnotation is null)
            return;
        Annotations.Remove(SelectedAnnotation);
        SelectAnnotation(null);
    }

    [RelayCommand]
    private void ClearAnnotations()
    {
        Annotations.Clear();
        SelectAnnotation(null);
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (_imageData is null)
            return;

        string defaultPng = $"{Path.GetFileNameWithoutExtension(_imageData.SourceFileName)}_annotated.png";
        string? pngPath = _dialogs.PickSaveFile("Export Annotated PNG & JSON", "PNG Image (*.png)|*.png", defaultPng);
        if (string.IsNullOrWhiteSpace(pngPath))
            return;

        await ExportToPathAsync(pngPath);
    }

    public async Task<bool> ExportToPathAsync(string pngPath)
    {
        if (_imageData is null)
            return false;

        string normalizedPng = Path.ChangeExtension(pngPath, ".png");
        string jsonPath = Path.ChangeExtension(normalizedPng, ".json");

        try
        {
            _imageExporter.ExportAnnotatedPng(
                normalizedPng,
                _pixelBuffer,
                _imageData.Columns,
                _imageData.Rows,
                Annotations.ToArray());

            var doc = new AnnotationSidecarDocument
            {
                SourceFileName = _imageData.SourceFileName,
                Modality = _imageData.Modality,
                WindowCenter = WindowCenter,
                WindowWidth = Math.Max(1.0, WindowWidth),
                Invert = InvertDisplay,
                RowSpacingMm = _imageData.RowSpacingMm,
                ColumnSpacingMm = _imageData.ColumnSpacingMm,
                Annotations = Annotations.ToList(),
                SavedAtUtc = DateTimeOffset.UtcNow,
            };
            await AnnotationSidecarStore.SaveAsync(jsonPath, doc);

            StatusText = $"Exported {Path.GetFileName(normalizedPng)} + {Path.GetFileName(jsonPath)} — {DisclaimerText}";
            return true;
        }
        catch (Exception ex)
        {
            _dialogs.ShowWarning("Export Failed", ex.Message);
            return false;
        }
    }

    [RelayCommand]
    private async Task LoadAnnotationsAsync()
    {
        if (_imageData is null)
            return;

        string? jsonPath = _dialogs.PickOpenFile("Load Saved Annotations", "JSON Files (*.json)|*.json");
        if (!string.IsNullOrWhiteSpace(jsonPath))
            await LoadAnnotationsFromPathAsync(jsonPath);
    }

    public async Task<bool> LoadAnnotationsFromPathAsync(string jsonPath)
    {
        if (_imageData is null)
            return false;

        try
        {
            AnnotationSidecarDocument doc = await AnnotationSidecarStore.LoadAsync(jsonPath);

            _suppressRender = true;
            WindowCenter = doc.WindowCenter;
            WindowWidth = Math.Max(1.0, doc.WindowWidth);
            InvertDisplay = doc.Invert;
            SelectedPreset = null;
            _suppressRender = false;
            RenderPixelsInPlace();

            Annotations.Clear();
            SelectAnnotation(null);
            foreach (AnnotationBase ann in doc.Annotations)
                Annotations.Add(ann);

            StatusText = $"Loaded {Annotations.Count} annotation(s) from {Path.GetFileName(jsonPath)}";
            return true;
        }
        catch (Exception ex)
        {
            _dialogs.ShowWarning("Load Annotations Failed", ex.Message);
            return false;
        }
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
            return;
        }

        if (rightButton)
        {
            _isWindowLevelDragging = true;
            return;
        }

        if (!leftButton)
            return;

        Point2D imgPt = _transform.ScreenToImage(screenPos);
        _drawStartImagePoint = imgPt;
        _lastImagePoint = imgPt;

        if (ActiveTool == ViewerTool.Select)
        {
            double hitTolerance = Math.Max(4.0, 8.0 / _transform.Scale);
            AnnotationBase? hit = null;
            for (int i = Annotations.Count - 1; i >= 0; i--)
            {
                if (Annotations[i].HitTest(imgPt, hitTolerance))
                {
                    hit = Annotations[i];
                    break;
                }
            }
            SelectAnnotation(hit);
            _isDraggingSelection = hit is not null;
            return;
        }

        if (ActiveTool == ViewerTool.Text)
        {
            string? text = _dialogs.PromptText("Add Text Overlay", "Enter annotation text:");
            if (!string.IsNullOrWhiteSpace(text))
            {
                var note = new TextAnnotation { Position = imgPt, Text = text.Trim() };
                Annotations.Add(note);
                SelectAnnotation(note);
            }
            return;
        }

        _activeAnnotation = ActiveTool switch
        {
            ViewerTool.Rectangle => new RectangleAnnotation { X = imgPt.X, Y = imgPt.Y },
            ViewerTool.Ellipse => new EllipseAnnotation { X = imgPt.X, Y = imgPt.Y },
            ViewerTool.Freehand => CreateFreehandStart(imgPt),
            ViewerTool.Line => new LineMeasurement { Start = imgPt, End = imgPt, Label = FormatLineLabel(imgPt, imgPt) },
            _ => null,
        };

        if (_activeAnnotation is not null)
        {
            _isDrawingAnnotation = true;
            Annotations.Add(_activeAnnotation);
            SelectAnnotation(_activeAnnotation);
        }
    }

    public void HandlePointerMove(Point2D screenPos, bool leftButton, bool middleButton, bool rightButton)
    {
        if (!HasImage)
            return;

        UpdateCursorReadout(screenPos);
        double dxScreen = screenPos.X - _lastScreenPoint.X;
        double dyScreen = screenPos.Y - _lastScreenPoint.Y;

        if (_isPanning && (middleButton || leftButton))
        {
            _transform.PanBy(dxScreen, dyScreen);
            _lastScreenPoint = screenPos;
            SyncTransformProperties();
            return;
        }

        if (_isWindowLevelDragging && rightButton)
        {
            double stepScale = Math.Max(1.0, WindowWidth / 250.0);
            _suppressRender = true;
            WindowWidth = Math.Max(1.0, Math.Round(WindowWidth + dxScreen * stepScale, 1));
            WindowCenter = Math.Round(WindowCenter + dyScreen * stepScale, 1);
            SelectedPreset = null;
            _suppressRender = false;
            _lastScreenPoint = screenPos;
            RenderPixelsInPlace();
            return;
        }

        if (!leftButton)
            return;

        Point2D imgPt = _transform.ScreenToImage(screenPos);
        if (_isDraggingSelection && SelectedAnnotation is not null)
        {
            SelectedAnnotation.Translate(imgPt.X - _lastImagePoint.X, imgPt.Y - _lastImagePoint.Y);
            _lastImagePoint = imgPt;
            return;
        }

        if (_isDrawingAnnotation && _activeAnnotation is not null)
        {
            switch (_activeAnnotation)
            {
                case RectangleAnnotation rect:
                    rect.SetBounds(_drawStartImagePoint, imgPt);
                    break;
                case EllipseAnnotation ellipse:
                    ellipse.SetBounds(_drawStartImagePoint, imgPt);
                    break;
                case FreehandAnnotation freehand:
                    freehand.AddPoint(imgPt);
                    break;
                case LineMeasurement line:
                    line.End = imgPt;
                    line.Label = FormatLineLabel(line.Start, line.End);
                    break;
            }
        }
    }

    public void HandlePointerUp()
    {
        if (_isDrawingAnnotation && _activeAnnotation is FreehandAnnotation freehand)
        {
            freehand.Simplify(epsilon: 1.5);
        }

        _isPanning = false;
        _isWindowLevelDragging = false;
        _isDrawingAnnotation = false;
        _isDraggingSelection = false;
        _activeAnnotation = null;
    }

    private void SelectAnnotation(AnnotationBase? item)
    {
        if (SelectedAnnotation is not null)
            SelectedAnnotation.IsSelected = false;
        SelectedAnnotation = item;
        if (item is not null)
            item.IsSelected = true;
    }

    private static FreehandAnnotation CreateFreehandStart(Point2D start)
    {
        var fh = new FreehandAnnotation();
        fh.AddPoint(start);
        return fh;
    }

    private string FormatLineLabel(Point2D start, Point2D end) =>
        DistanceCalculator.MeasureDistance(
            start,
            end,
            _imageData?.RowSpacingMm,
            _imageData?.ColumnSpacingMm).FormattedLabel;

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

    partial void OnActiveToolChanged(ViewerTool value)
    {
        OnPropertyChanged(nameof(IsPanToolActive));
        OnPropertyChanged(nameof(IsSelectToolActive));
        OnPropertyChanged(nameof(IsRectangleToolActive));
        OnPropertyChanged(nameof(IsEllipseToolActive));
        OnPropertyChanged(nameof(IsFreehandToolActive));
        OnPropertyChanged(nameof(IsLineToolActive));
        OnPropertyChanged(nameof(IsTextToolActive));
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
