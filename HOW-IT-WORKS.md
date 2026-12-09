# How MedView Works (Plain-Language Guide & Interview Prep)

**Disclaimer:** Learning project, not for diagnosis. Not for clinical use.

---

## 1. Tour of Folders and Files

* **`src/MedView.Core/`** — All non-UI imaging, geometry, annotation, DICOM reading, and JSON storage code (zero WPF dependencies):
  * **`Dicom/DicomImageLoader.cs`, `DicomImageData.cs`, `DicomLoadException.cs`** — Uses `fo-dicom 5.2.6` only to parse DICOM tags and extract raw frame-0 pixel bytes. Converts 8-bit/16-bit (signed or unsigned, little or big endian) pixels into `double[]` using `raw * RescaleSlope + RescaleIntercept`, reads `PixelSpacing` and file window defaults, flags `MONOCHROME1` inversion, rejects compressed files cleanly, and keeps patient tags strictly in memory.
  * **`Imaging/WindowLevelEngine.cs` & `WindowLevelPreset.cs`** — Implements the DICOM PS3.3 C.11.2.1.2 linear brightness/contrast formula and holds editable clinical presets (`Soft tissue`, `Brain`, `Lung`, `Bone`).
  * **`Geometry/Point2D.cs`, `ViewportTransform.cs`, `DistanceCalculator.cs`** — Converts screen points <-> image-pixel coordinates, zooms around the cursor without shifting the pixel under the mouse, and measures calibrated millimeter distances across non-square pixels.
  * **`Annotations/`** — Models (`RectangleAnnotation`, `EllipseAnnotation`, `FreehandAnnotation` with Ramer–Douglas–Peucker point reduction, `LineMeasurement`, `TextAnnotation`) storing all coordinates in **image pixels** and supporting hit-testing + translation.
  * **`Serialization/AnnotationSidecar.cs`** — Saves and reloads polymorphic JSON sidecars (`$type` discriminators) with window/level parameters and zero patient fields.
* **`src/MedView.App/`** — WPF desktop app using **MVVM** (`CommunityToolkit.Mvvm 8.4.2`):
  * **`ViewModels/MainViewModel.cs`** — Holds one reusable `Gray8` `WriteableBitmap`, updates pixels in place via `WritePixels`, binds `ObservableCollection<AnnotationBase>`, handles tool selection, right-drag W/L, pan/zoom, export, and reload.
  * **`Services/PngAnnotationExporter.cs`** — Uses `DrawingVisual` + `RenderTargetBitmap` + `PngBitmapEncoder` to save annotated PNGs at exact native image resolution (`width x height`).
  * **`MainWindow.xaml` & `MainWindow.xaml.cs`** — Shares one `TransformGroup` across `<Image>` and the bound `<ItemsControl><Canvas>`, with code-behind only forwarding mouse events.
* **`tests/MedView.Tests/`** — 33 automated `NUnit` tests + `Coverlet` + `ReportGenerator` reaching **95.4% line coverage** across Core (`96.5%`) and ViewModels (`94%`).

---

## 2. Five Key Design Decisions (and Why)

1. **Using `fo-dicom` only for reading pixels, not rendering:**
   * *Why:* Writing our own DICOM PS3.3 linear `WindowLevelEngine` in `MedView.Core` keeps window/level math transparent, fast, and 100% unit-tested without WPF/imaging runtime dependencies.
2. **In-place `WriteableBitmap` pixel updates (`WritePixels`):**
   * *Why:* Allocating a new `BitmapSource` on every mouse-move pixel during right-button window/level dragging causes GC pressure and stutter. Updating one pre-allocated `_pixelBuffer` and `WriteableBitmap` in place stays smooth on 512×512+ scans.
3. **Storing every annotation exclusively in image-pixel coordinates:**
   * *Why:* If shapes were stored in screen coordinates, zooming or panning would make annotations drift off anatomical structures. Sharing one `TransformGroup` over `<Image>` and `<Canvas>` keeps shapes glued to pixels at any zoom from `10%` to `3200%`.
4. **Native-resolution `DrawingVisual` PNG export instead of screenshotting:**
   * *Why:* Screenshotting the WPF control exports at current zoom/pan and Windows DPI scaling (distorting pixels). Rendering into `RenderTargetBitmap(cols, rows, 96, 96)` guarantees native resolution every time.
5. **Polymorphic `System.Text.Json` sidecar excluding patient fields:**
   * *Why:* `[JsonPolymorphic]` serializes all 5 annotation subclasses cleanly into one typed `annotations` list while omitting patient identifiers and directory paths to preserve privacy.

---

## 3. Fifteen Likely Interview Questions (Based on This Code)

1. **Walk through the DICOM PS3.3 linear window/level equation in `WindowLevelEngine`.**
   * First raw pixel integers convert to modality units (`raw * slope + intercept`, e.g., Hounsfield units in CT). Then values below `c - 0.5 - (w - 1)/2` clamp to `0`, values above `c - 0.5 + (w - 1)/2` clamp to `255`, and values inside map linearly via `((x - (c - 0.5)) / (w - 1) + 0.5) * 255`. Notice how checking the inequalities first avoids dividing by `w - 1 = 0` when `width == 1`.
2. **Why did you handle `BitsStored < BitsAllocated` and `PixelRepresentation == 1` manually in `DicomImageLoader`?**
   * Signed 16-bit CT scans store negative air values (like `-1000 HU`) in two's complement; unused high overlay bits can sit above `BitsStored`, so masking to `BitsStored` bits and sign-extending when `IsSigned` is true prevents huge positive overflow artifacts.
3. **How do you make zooming around the cursor keep the exact anatomical point stationary?**
   * Before updating `Scale`, `ViewportTransform.ZoomAroundCursor` computes `ratio = newScale / oldScale` and solves `newOffset = cursor - (cursor - oldOffset) * ratio`, so `ScreenToImage(cursor)` before and after zooming evaluates to the identical image pixel.
4. **Why use `RenderOptions.BitmapScalingMode="NearestNeighbor"` on the image?**
   * At high zoom (up to `3200%`), default bilinear filtering blurs pixel boundaries. `NearestNeighbor` preserves crisp pixel edges important for precise measurement placement.
5. **How does XAML render five different annotation classes on the Canvas?**
   * `MainViewModel.Annotations` is an `ObservableCollection<AnnotationBase>` bound to an `<ItemsControl>` whose `ItemsPanel` is a `<Canvas>`, with typed `<DataTemplate DataType="...">` entries for `RectangleAnnotation`, `EllipseAnnotation`, `FreehandAnnotation`, `LineMeasurement`, and `TextAnnotation`.
6. **Why does `AnnotationBase` implement `INotifyPropertyChanged` directly in `MedView.Core`?**
   * So `MedView.Core` stays completely free of UI/MVVM NuGet packages while WPF still receives live property updates as shapes are dragged or resized.
7. **How does Ramer–Douglas–Peucker (`FreehandAnnotation.Simplify`) work?**
   * On mouse-up, it finds the point farthest perpendicular distance from the chord between the first and last points. If that distance is `<= epsilon` (`1.5 px`), intermediate points collapse to a straight segment; otherwise it splits recursively at the peak point, drastically shrinking vertex count while preserving curves.
8. **How do you compute distance in millimetres when pixels are non-square?**
   * Using DICOM `PixelSpacing` `[rowSpacingMm, columnSpacingMm]`: `sqrt((dx * columnSpacing)^2 + (dy * rowSpacing)^2)`, scaling horizontal pixel delta by column spacing and vertical delta by row spacing.
9. **What happens if `PixelSpacing` is missing from a DICOM file?**
   * `DistanceCalculator` sets `IsCalibrated = false`, `Millimeters = null`, and formats the label honestly as `"{px:0.0} px (uncalibrated)"`.
10. **Why scale `hitTolerance` inversely with zoom (`Math.Max(4.0, 8.0 / Scale)`) in `Select`?**
    * Because hit-testing happens in image pixels; when zoomed out (`Scale = 0.25`), an `8 px` visual mouse tolerance corresponds to `32` image pixels, keeping thin lines clickable at any zoom.
11. **Why does `PngAnnotationExporter` use `DrawingVisual` + `RenderTargetBitmap` at `96` DPI?**
    * It renders the base `Gray8` bitmap and vector geometry offscreen at exact `(Columns, Rows)` pixel dimensions regardless of window zoom, pan, or display scaling.
12. **How do you prevent `MVVMTK0034` / extra re-renders when loading a file or applying a preset?**
    * `MainViewModel` sets `_suppressRender = true` while updating `WindowCenter`, `WindowWidth`, and `InvertDisplay` together, then triggers a single `RenderPixelsInPlace()` pass.
13. **What happens when a user opens a JPEG2000-compressed or non-DICOM file?**
    * `DicomImageLoader` detects `ds.InternalTransferSyntax.IsEncapsulated` (or catches parse failures) and throws `DicomLoadException` with a clear message shown via `IDialogService.ShowWarning`.
14. **How did you achieve 95.4% coverage without fragile UI automation?**
    * Keeping all math, parsing, transforms, annotations, and serialization in `MedView.Core`, injecting `IDicomFileService`/`IDialogService`/`IImageExporter` into `MainViewModel`, and excluding XAML-generated code-behind in `coverlet.runsettings` while using `[Apartment(ApartmentState.STA)]` for `RenderTargetBitmap` tests.
15. **What did your tests NOT cover?**
    * Live WPF mouse pointer hit-testing inside `MainWindow.xaml.cs` visual tree, physical multi-monitor DPI rendering, and compressed DICOM codec plugins (`fo-dicom.Codecs`).
