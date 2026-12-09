# Pull Request & Code Review Checklist

- [ ] **Layer Separation:** Core logic stays in `MedView.Core` with zero WPF imports; `MainWindow.xaml.cs` only forwards pointer events.
- [ ] **Coordinate Integrity:** All annotations store image-pixel coordinates; zoom/pan transform applies identically to image and overlay.
- [ ] **Performance:** `WriteableBitmap` is allocated once per loaded scan and updated in place on window/level adjustments.
- [ ] **Privacy:** Exported PNG/JSON never include patient name, ID, birth date, or full filesystem paths.
- [ ] **Tests & Coverage:** All NUnit tests pass (`dotnet test`) and Coverlet coverage across Core + ViewModels remains >= 85%.
