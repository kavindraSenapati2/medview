# MedView Resume Verification Checklist

**Disclaimer:** Learning project, not for diagnosis. Not for clinical use.

| Resume Claim | Evidence in Repository | Status | What Still Requires Your Action |
|---|---|---|---|
| WPF desktop app in C# (.NET), MVVM architecture, loading, displaying and annotating DICOM images with zoom, pan, and window/level adjustment | [MainWindow.xaml](src/MedView.App/MainWindow.xaml), [MainViewModel.cs](src/MedView.App/ViewModels/MainViewModel.cs), [DicomImageLoader.cs](src/MedView.Core/Dicom/DicomImageLoader.cs), [WindowLevelEngine.cs](src/MedView.Core/Imaging/WindowLevelEngine.cs), [ViewportTransform.cs](src/MedView.Core/Geometry/ViewportTransform.cs) | **Done** | Launch `dotnet run --project src/MedView.App/MedView.App.csproj` on your desktop with a sample DICOM and capture screenshots. |
| ROI annotation tools (rectangle, ellipse, freehand), distance measurement, text overlays, built with WPF Canvas and XAML data binding | [AnnotationBase.cs](src/MedView.Core/Annotations/AnnotationBase.cs), [ShapeAnnotations.cs](src/MedView.Core/Annotations/ShapeAnnotations.cs), [FreehandAnnotation.cs](src/MedView.Core/Annotations/FreehandAnnotation.cs), [LineAndTextAnnotations.cs](src/MedView.Core/Annotations/LineAndTextAnnotations.cs), [DistanceCalculator.cs](src/MedView.Core/Geometry/DistanceCalculator.cs), `<ItemsControl><Canvas>` in [MainWindow.xaml](src/MedView.App/MainWindow.xaml) | **Done** | — |
| Export of annotated images to PNG with JSON metadata persistence | [PngAnnotationExporter.cs](src/MedView.App/Services/PngAnnotationExporter.cs) (native resolution `DrawingVisual`), [AnnotationSidecar.cs](src/MedView.Core/Serialization/AnnotationSidecar.cs) (polymorphic JSON + reload), [ExportAndReloadTests.cs](tests/MedView.Tests/ExportAndReloadTests.cs) | **Done** | — |
| NUnit tests with 85%+ coverage | **33 NUnit tests passed**, Coverlet + ReportGenerator measured **95.4% line coverage** across `MedView.Core` (`96.5%`) and `MainViewModel` (`94%`), excluding XAML code-behind ([coverlet.runsettings](coverlet.runsettings)) | **Done (Exceeds 85% at 95.4%)** | Note honestly if asked that 95.4% is measured across `MedView.Core` + ViewModels (excluding XAML code-behind). |
| Structured code review, technical documentation | [docs/REVIEW.md](docs/REVIEW.md), [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [docs/PR-CHECKLIST.md](docs/PR-CHECKLIST.md), [HOW-IT-WORKS.md](HOW-IT-WORKS.md) | **Done** | Read `HOW-IT-WORKS.md` until you can explain all 3 coordinate spaces, PS3.3 W/L math, and the 15 Q&As cleanly. |
| Git version control | Branch-per-milestone history (`c1-setup-dicom` through `c10-docs-review`) merged cleanly to `main` | **Partly** | Create an empty `medview` repository on GitHub and push local branches + `main`. |

## Screenshots to Capture Manually

Run `dotnet run --project src/MedView.App/MedView.App.csproj` (you can open `c:/Users/Kavindra/Desktop/Work/scanassist/samples/synthetic_ct_256.dcm`!) and save into `docs/screenshots/`:
1. `docs/screenshots/01-dicom-window-level.png` — Scan open with metadata panel and Window/Level controls visible.
2. `docs/screenshots/02-annotations-zoomed.png` — Zoomed in with Rectangle, Ellipse, Freehand, mm Distance measurement, and Text annotation.
3. `docs/screenshots/03-exported-png-json.png` — Exported native-resolution PNG and JSON sidecar opened side by side.
