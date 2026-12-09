# MedView

Windows WPF DICOM medical image viewer, window/level workstation, and ROI annotation tool built with C# (.NET 9), `fo-dicom 5.2.6`, `CommunityToolkit.Mvvm 8.4.2`, and NUnit + Coverlet.

> **Disclaimer:** **Learning project, not for diagnosis. Not for clinical use.** Always use synthetic or public de-identified scans. Never commit or export patient-identifying data.

## Features

- **Uncompressed DICOM Loading (`fo-dicom 5.2.6`):**
  - Supports 8-bit and 16-bit (signed & unsigned, little-endian & big-endian) uncompressed DICOM files.
  - Applies `RescaleSlope` and `RescaleIntercept`, detects `MONOCHROME1` photometric interpretation, extracts `PixelSpacing`, reads frame 0 on multi-frame studies, and raises friendly messages on missing/corrupt/compressed files.
  - Patient tags stay strictly in memory for UI display and are never exported.
- **DICOM PS3.3 C.11.2.1.2 Linear Window/Level Engine:**
  - In-place `WriteableBitmap` (`PixelFormats.Gray8`) updates on mouse drag with zero per-frame bitmap reallocation.
  - Right-button drag adjusts Center (vertical) & Width (horizontal), plus sliders, **Soft tissue / Brain / Lung / Bone** presets, Invert toggle, and Reset W/L.
- **Zoom & Pan:** Shared `TransformGroup` across `<Image>` and annotation `<Canvas>`, mouse-wheel zoom around the cursor (`10%` to `3200%`), `NearestNeighbor` pixel scaling, Pan tool / middle-drag pan, **Fit**, **100%**, and **Reset**.
- **Image-Pixel Annotation Tools (Canvas + XAML Data Binding):**
  - **Rectangle**, **Ellipse**, **Freehand** (with Ramer–Douglas–Peucker simplification), **Distance Measurement** (calibrated `mm` via anisotropic `PixelSpacing` or `"uncalibrated"` pixel fallback), and **Text Overlay**.
  - **Select** tool to hit-test, drag-move, and Delete shapes.
- **Native-Resolution Export & Session Reload:**
  - Exports annotated **PNG** at exact native image width × height via `DrawingVisual` + `RenderTargetBitmap` (independent of zoom or DPI).
  - Writes/reloads de-identified **JSON** sidecar files (`System.Text.Json` polymorphic serialization) preserving window/level settings and all 5 annotation types.

## Build, Run, and Test

```powershell
dotnet build MedView.sln
dotnet run --project src/MedView.App/MedView.App.csproj
```

Run NUnit tests and Coverlet coverage (Core + ViewModels):

```powershell
dotnet test MedView.sln --settings coverlet.runsettings --collect:"XPlat Code Coverage"
dotnet tool restore
dotnet tool run reportgenerator -reports:"tests/MedView.Tests/TestResults/**/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:"TextSummary;Html"
```

Latest verified test & coverage result: **33 NUnit tests passed, 95.4% line coverage** across `MedView.Core` (`96.5%`) and `MainViewModel` (`94%`), excluding XAML code-behind.

## Screenshots (To Be Added After Local Desktop Run)

- `docs/screenshots/01-dicom-window-level.png` — Loaded CT scan with metadata panel and Lung/Bone preset applied.
- `docs/screenshots/02-annotations-zoomed.png` — Zoomed image showing Rectangle, Ellipse, Freehand, mm Distance line, and Text overlay.
- `docs/screenshots/03-exported-png-json.png` — Native-resolution PNG export alongside its de-identified JSON sidecar.

## Limitations

- Compressed DICOM transfer syntaxes (such as JPEG2000/RLE) show a friendly "not supported" message because extra codec packages are not bundled.
- Multi-frame DICOM studies display the first frame only.
- Intended strictly for learning and software engineering demonstration — **not for clinical diagnosis**.
