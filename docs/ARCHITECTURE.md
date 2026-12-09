# MedView Architecture

**Disclaimer:** Learning project, not for diagnosis. Not for clinical use.

## 1. Layering & Dependency Direction

- **`MedView.Core` (`net9.0`, zero WPF references):**
  - `Dicom/`: `DicomImageLoader`, `DicomImageData`, `DicomLoadException` (uses `fo-dicom 5.2.6` strictly for tag parsing and raw frame-0 bytes).
  - `Imaging/`: `WindowLevelEngine` (PS3.3 C.11.2.1.2 linear window/level math), `WindowLevelPresets`.
  - `Geometry/`: `Point2D`, `ViewportTransform`, `DistanceCalculator`.
  - `Annotations/`: `AnnotationBase`, `RectangularAnnotationBase`, `RectangleAnnotation`, `EllipseAnnotation`, `FreehandAnnotation`, `LineMeasurement`, `TextAnnotation`.
  - `Serialization/`: `AnnotationSidecarDocument`, `AnnotationSidecarStore`.
- **`MedView.App` (`net9.0-windows`, WPF + CommunityToolkit.Mvvm):**
  - `ViewModels/MainViewModel.cs`: owns `DisplayBitmap` (`WriteableBitmap`), `ObservableCollection<AnnotationBase>`, active tool state, window/level properties, and commands.
  - `Services/`: `IDialogService`, `IDicomFileService`, `IImageExporter` (`PngAnnotationExporter`).
  - `Converters/`: `Point2DListToPointCollectionConverter`, `SelectionToBrushConverter`.
  - `MainWindow.xaml` + thin `MainWindow.xaml.cs` (forwards raw pointer events to `MainViewModel` only).
- **`MedView.Tests` (`net9.0-windows`, NUnit + Coverlet):** tests Core + `MainViewModel` (`95.4%` line coverage).

## 2. Three Coordinate Spaces

1. **Image Pixels `(ix, iy)`:** Origin `(0, 0)` at top-left pixel of the DICOM slice (`0..Columns`, `0..Rows`). **All annotations are stored exclusively in image pixels.**
2. **Viewport `(vx, vy)`:** Shared `Grid` inside `ViewportSurface` applies a single `TransformGroup` (`ScaleTransform(ZoomScale)` + `TranslateTransform(PanX, PanY)`) to both `<Image>` and the `<ItemsControl><Canvas>` overlay, keeping annotations locked to anatomy across zoom and pan.
3. **Screen `(sx, sy)`:** Mouse coordinates reported by WPF relative to `ViewportSurface`. `ViewportTransform.ScreenToImage` and `ImageToScreen` convert between spaces; `ZoomAroundCursor` solves `newOffset = cursor - (cursor - oldOffset) * (newScale / oldScale)` so the pixel under the cursor stays stationary.

## 3. Rendering, Native PNG Export & JSON Sidecar

- **In-Place Display Update:** `MainViewModel` allocates one `Gray8` `WriteableBitmap` per file and updates `_pixelBuffer` via `WindowLevelEngine.Apply` + `WriteableBitmap.WritePixels(...)` on each window/level drag.
- **Native PNG Export (`PngAnnotationExporter`):** Renders the base grayscale pixels and vector shapes into a `DrawingVisual` and rasterizes via `RenderTargetBitmap(width, height, 96, 96, Pbgra32)` -> `PngBitmapEncoder`, guaranteeing exact DICOM pixel dimensions regardless of UI zoom or monitor DPI.
- **JSON Sidecar (`AnnotationSidecarStore`):** Uses `[JsonPolymorphic]` / `[JsonDerivedType]` to serialize `schemaVersion`, basename-only `sourceFileName`, `modality`, `windowCenter`, `windowWidth`, `invert`, `rowSpacingMm`, `columnSpacingMm`, polymorphic `annotations`, and `savedAtUtc` — omitting all patient identifiers.
