# MedView Structured Self-Review

**Date:** 2026-12-09  
**Scope:** `MedView.Core`, `MedView.App`, and `MedView.Tests` (Milestones C1–C9)

## Review Checklist & Findings

| Area | Check & Findings | Action Taken |
|---|---|---|
| **Naming & Clarity** | Clear domain-specific naming (`DicomImageLoader`, `WindowLevelEngine`, `ViewportTransform`, `DistanceCalculator`, `AnnotationSidecarStore`). | Verified public symbols have concise XML summaries. |
| **Duplicated Code** | Early C2 `WindowLevelEngine` duplicated linear mapping across `MapValue` and `Apply`; C6 `RectangleAnnotation` and `EllipseAnnotation` duplicated `X/Y/Width/Height/SetBounds/Translate`. | Refactored `WindowLevelEngine.MapCore` single helper and extracted `RectangularAnnotationBase`. |
| **Compiler & Analyzer Warnings** | Initial C3 `MainViewModel` triggered 3 `MVVMTK0034` warnings by mutating backing fields `_windowCenter`/`_windowWidth`/`_invertDisplay` directly. | Replaced with `_suppressRender` guard assigning generated properties cleanly; **0 warnings** in build. |
| **Error Handling** | Checked missing files, corrupt non-DICOM files, missing `PixelData`, `SamplesPerPixel != 1`, compressed transfer syntaxes (`JPEG2000Lossless`), bad JSON, and unknown `schemaVersion`. | All raise typed friendly exceptions (`DicomLoadException` / `InvalidDataException`) and display `IDialogService.ShowWarning` without crashing. |
| **Threading & Responsiveness** | DICOM file I/O runs via `DicomFile.OpenAsync`; W/L mouse drags overwrite a pre-allocated `_pixelBuffer` and `WriteableBitmap.WritePixels` in place with zero per-frame bitmap allocations. | Verified in `ViewerViewModelTests.LoadFile_PopulatesMetadataAndUpdatesWriteableBitmapInPlace`. |
| **Edge Cases** | Tested PS3.3 `Width == 1` step boundary (`denom == 0` avoided by inequalities), signed 16-bit negative values, big-endian byte order, `MONOCHROME1` inversion, non-square `PixelSpacing`, zero-length line, collinear vs peaked RDP freehand simplification, and overlapping hit-test z-order. | Added dedicated NUnit assertions in `DicomLoaderTests`, `WindowLevelTests`, `DistanceMeasurementTests`, `AnnotationTests`, and `EdgeCasesAndCoverageTests`. |
| **Privacy & Safety** | Verified `AnnotationSidecarDocument` excludes patient name, ID, and birth date and strips directory paths from `sourceFileName`; safety disclaimer shown in title bar, toolbar, status bar, and README. | Verified via assertions in `ExportAndReloadTests`. |
