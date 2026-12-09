# MedView Progress

**Disclaimer:** Learning project, not for diagnosis. Not for clinical use.

## Quick Commands

- **Build solution:** `dotnet build MedView.sln`
- **Run all tests:** `dotnet test MedView.sln`
- **Run tests with coverage:** `dotnet test MedView.sln --settings coverlet.runsettings --collect:"XPlat Code Coverage"`
- **Generate ReportGenerator summary:** `dotnet tool restore; dotnet tool run reportgenerator -reports:"tests/MedView.Tests/TestResults/**/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:"TextSummary;Html"`
- **Run the app:** `dotnet run --project src/MedView.App/MedView.App.csproj`

## Milestones

| ID | Milestone | Branch | Status | Notes |
|---|---|---|---|---|
| C1 | Setup and DICOM loading (Core) | `c1-setup-dicom` | done | 5 NUnit tests passing (u16, s16, slope/intercept, MONOCHROME1, defaults, error) |
| C2 | Window/level engine (Core) | `c2-window-level` | done | 13 total NUnit tests passing (PS3.3 linear W/L, edges, invert, presets) |
| C3 | WPF viewer shell (WriteableBitmap) | `c3-wpf-viewer` | done | 15 total NUnit tests passing (in-place WriteableBitmap + metadata + error popup) |
| C4 | Zoom and pan | `c4-zoom-pan` | done | 19 total NUnit tests passing (cursor zoom, 10%-3200% clamp, Fit/100%) |
| C5 | Window/level controls | `c5-window-level-ui` | done | 20 total NUnit tests passing (right-drag W/L, presets, invert, reset) |
| C6 | Annotation tools (Canvas + MVVM) | `c6-annotations` | done | 22 total NUnit tests passing (5 types, RDP freehand, select/move/delete) |
| C7 | Distance measurement in mm | `c7-measurement` | done | 27 total NUnit tests passing (square, non-square, zero, uncalibrated) |
| C8 | Export (PNG + JSON) and reload | `c8-export-reload` | done | 30 total NUnit tests passing (native PNG + JSON round-trip) |
| C9 | Tests and coverage (Coverlet + ReportGenerator) | `c9-coverage` | done | 33 NUnit tests passing; 95.4% line coverage across Core (96.5%) + ViewModels (94%) |
| C10 + Part 5 | Docs, self-review, CI, HOW-IT-WORKS, RESUME-CHECK | `c10-docs-review` | done | README, ARCHITECTURE, REVIEW, PR-CHECKLIST, CI, HOW-IT-WORKS, RESUME-CHECK |

## Known Issues

- Compressed DICOM transfer syntaxes are not supported without an external codec package (displays a friendly message).
- GitHub CLI (`gh`) is not installed, so remote creation on GitHub must be done by the owner before pushing.
