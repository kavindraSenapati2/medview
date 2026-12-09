using System.Windows.Media.Imaging;
using MedView.App.Services;
using MedView.App.ViewModels;
using MedView.Core.Annotations;
using MedView.Core.Geometry;
using MedView.Core.Serialization;

namespace MedView.Tests;

public class ExportAndReloadTests
{
    private string _tempDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"medview_c8_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Test]
    public async Task SidecarJson_RoundTripsAllFiveAnnotationTypesWithoutPatientFields()
    {
        string jsonPath = Path.Combine(_tempDir, "study_annotated.json");
        var rect = new RectangleAnnotation { X = 10, Y = 20, Width = 30, Height = 40 };
        var ellipse = new EllipseAnnotation { X = 50, Y = 60, Width = 20, Height = 25 };
        var freehand = new FreehandAnnotation { Points = [new Point2D(5, 5), new Point2D(15, 25)] };
        var line = new LineMeasurement { Start = new Point2D(0, 0), End = new Point2D(30, 40), Label = "25.0 mm" };
        var note = new TextAnnotation { Position = new Point2D(70, 80), Text = "ROI 1" };

        var doc = new AnnotationSidecarDocument
        {
            SourceFileName = @"C:\private\JohnDoe_999\scan.dcm",
            Modality = "CT",
            WindowCenter = 40,
            WindowWidth = 400,
            Invert = false,
            RowSpacingMm = 0.5,
            ColumnSpacingMm = 0.5,
            Annotations = [rect, ellipse, freehand, line, note],
        };

        await AnnotationSidecarStore.SaveAsync(jsonPath, doc);
        string rawJson = await File.ReadAllTextAsync(jsonPath);

        Assert.That(rawJson, Does.Not.Contain("JohnDoe"));
        Assert.That(rawJson, Does.Not.Contain("patientName").IgnoreCase);
        Assert.That(rawJson, Does.Not.Contain("patientId").IgnoreCase);
        Assert.That(rawJson, Does.Not.Contain("patientBirthDate").IgnoreCase);

        AnnotationSidecarDocument reloaded = await AnnotationSidecarStore.LoadAsync(jsonPath);
        Assert.That(reloaded.SourceFileName, Is.EqualTo("scan.dcm"));
        Assert.That(reloaded.Annotations, Has.Count.EqualTo(5));
        Assert.That(reloaded.Annotations[0], Is.InstanceOf<RectangleAnnotation>());
        Assert.That(reloaded.Annotations[1], Is.InstanceOf<EllipseAnnotation>());
        Assert.That(reloaded.Annotations[2], Is.InstanceOf<FreehandAnnotation>());
        Assert.That(reloaded.Annotations[3], Is.InstanceOf<LineMeasurement>());
        Assert.That(reloaded.Annotations[4], Is.InstanceOf<TextAnnotation>());
        Assert.That(((LineMeasurement)reloaded.Annotations[3]).Label, Is.EqualTo("25.0 mm"));
    }

    [Test]
    public void SidecarJson_RejectsUnknownSchemaVersion()
    {
        string badVersionPath = Path.Combine(_tempDir, "future.json");
        File.WriteAllText(badVersionPath, "{\"schemaVersion\": 99, \"annotations\": []}");
        Assert.ThrowsAsync<InvalidDataException>(() => AnnotationSidecarStore.LoadAsync(badVersionPath));
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public async Task ExportAndReload_WritesNativeResolutionPngIndependentOfZoomAndRestoresAnnotations()
    {
        const int width = 200;
        const int height = 150;
        string dcmPath = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "native.dcm"),
            height, width,
            unsigned16: Enumerable.Repeat((ushort)1064, width * height).ToArray(),
            pixelSpacing: (0.5, 0.5));

        var dialogs = new FakeDialogService();
        var vm = new MainViewModel(new DefaultDicomFileService(), dialogs);
        await vm.LoadFileAsync(dcmPath);

        // Zoom heavily to 350% before exporting to prove PNG stays native 200x150!
        vm.UpdateViewportSize(800, 600);
        vm.HandleMouseWheel(new Point2D(400, 300), 120);
        vm.HandleMouseWheel(new Point2D(400, 300), 120);
        vm.HandleMouseWheel(new Point2D(400, 300), 120);

        vm.Annotations.Add(new RectangleAnnotation { X = 10, Y = 15, Width = 50, Height = 40 });
        vm.Annotations.Add(new EllipseAnnotation { X = 80, Y = 30, Width = 30, Height = 30 });
        vm.Annotations.Add(new FreehandAnnotation { Points = [new Point2D(20, 100), new Point2D(50, 110)] });
        vm.Annotations.Add(new LineMeasurement { Start = new Point2D(10, 10), End = new Point2D(50, 10), Label = "20.0 mm" });
        vm.Annotations.Add(new TextAnnotation { Position = new Point2D(120, 100), Text = "Test" });

        string outPng = Path.Combine(_tempDir, "exported.png");
        Assert.That(await vm.ExportToPathAsync(outPng), Is.True);
        Assert.That(File.Exists(outPng), Is.True);
        Assert.That(File.Exists(Path.ChangeExtension(outPng, ".json")), Is.True);

        // Verify PNG pixel resolution matches DICOM native 200x150
        using (var fs = File.OpenRead(outPng))
        {
            var decoder = new PngBitmapDecoder(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapFrame frame = decoder.Frames[0];
            Assert.That(frame.PixelWidth, Is.EqualTo(width));
            Assert.That(frame.PixelHeight, Is.EqualTo(height));
        }

        // Clear and reload from JSON sidecar
        vm.ClearAnnotationsCommand.Execute(null);
        Assert.That(vm.Annotations, Is.Empty);

        Assert.That(await vm.LoadAnnotationsFromPathAsync(Path.ChangeExtension(outPng, ".json")), Is.True);
        Assert.That(vm.Annotations, Has.Count.EqualTo(5));
        Assert.That(((TextAnnotation)vm.Annotations[4]).Text, Is.EqualTo("Test"));
    }
}
