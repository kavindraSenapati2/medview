using System.Buffers.Binary;
using FellowOakDicom;
using FellowOakDicom.Imaging;
using FellowOakDicom.IO.Buffer;
using MedView.App.Services;
using MedView.App.ViewModels;
using MedView.Core.Annotations;
using MedView.Core.Dicom;
using MedView.Core.Geometry;
using MedView.Core.Imaging;
using MedView.Core.Serialization;

namespace MedView.Tests;

public class EdgeCasesAndCoverageTests
{
    private string _tempDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"medview_c9_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Test]
    public void DicomLoader_Supports8Bit_BigEndian_PatientDisplay_AndRejectsCompressedOrRgb()
    {
        // 8-bit unsigned DICOM with PatientName (kept strictly in memory)
        var ds8 = new DicomDataset(DicomTransferSyntax.ExplicitVRLittleEndian);
        ds8.Add(DicomTag.SOPClassUID, DicomUID.SecondaryCaptureImageStorage);
        ds8.Add(DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
        ds8.Add(DicomTag.Modality, "OT");
        ds8.Add(DicomTag.PatientName, "DOE^JANE");
        ds8.Add(DicomTag.Rows, (ushort)2);
        ds8.Add(DicomTag.Columns, (ushort)2);
        ds8.Add(DicomTag.SamplesPerPixel, (ushort)1);
        ds8.Add(DicomTag.PhotometricInterpretation, "MONOCHROME2");
        ds8.Add(DicomTag.BitsAllocated, (ushort)8);
        ds8.Add(DicomTag.BitsStored, (ushort)8);
        ds8.Add(DicomTag.HighBit, (ushort)7);
        ds8.Add(DicomTag.PixelRepresentation, (ushort)0);
        var px8 = DicomPixelData.Create(ds8, true);
        px8.AddFrame(new MemoryByteBuffer([10, 20, 30, 40]));
        string path8 = Path.Combine(_tempDir, "u8.dcm");
        new DicomFile(ds8).Save(path8);

        DicomImageData data8 = DicomImageLoader.Load(path8);
        Assert.That(data8.RescaledValues, Is.EqualTo(new[] { 10.0, 20.0, 30.0, 40.0 }));
        Assert.That(data8.InMemoryPatientDisplay, Does.Contain("DOE^JANE"));

        // Explicit VR Big Endian 16-bit
        var dsBe = new DicomDataset(DicomTransferSyntax.ExplicitVRBigEndian);
        dsBe.Add(DicomTag.SOPClassUID, DicomUID.CTImageStorage);
        dsBe.Add(DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
        dsBe.Add(DicomTag.Modality, "CT");
        dsBe.Add(DicomTag.Rows, (ushort)2);
        dsBe.Add(DicomTag.Columns, (ushort)1);
        dsBe.Add(DicomTag.SamplesPerPixel, (ushort)1);
        dsBe.Add(DicomTag.PhotometricInterpretation, "MONOCHROME2");
        dsBe.Add(DicomTag.BitsAllocated, (ushort)16);
        dsBe.Add(DicomTag.BitsStored, (ushort)16);
        dsBe.Add(DicomTag.HighBit, (ushort)15);
        dsBe.Add(DicomTag.PixelRepresentation, (ushort)0);
        byte[] beBytes = new byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(beBytes.AsSpan(0, 2), 1024);
        BinaryPrimitives.WriteUInt16BigEndian(beBytes.AsSpan(2, 2), 1064);
        var pxBe = DicomPixelData.Create(dsBe, true);
        pxBe.AddFrame(new MemoryByteBuffer(beBytes));
        string pathBe = Path.Combine(_tempDir, "be.dcm");
        new DicomFile(dsBe).Save(pathBe);

        DicomImageData dataBe = DicomImageLoader.Load(pathBe);
        Assert.That(dataBe.RescaledValues, Is.EqualTo(new[] { 1024.0, 1064.0 }));

        // No pixel data
        var dsNoPx = new DicomDataset(DicomTransferSyntax.ExplicitVRLittleEndian);
        dsNoPx.Add(DicomTag.SOPClassUID, DicomUID.CTImageStorage);
        dsNoPx.Add(DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
        string pathNoPx = Path.Combine(_tempDir, "nopx.dcm");
        new DicomFile(dsNoPx).Save(pathNoPx);
        Assert.Throws<DicomLoadException>(() => DicomImageLoader.Load(pathNoPx));

        // RGB SamplesPerPixel = 3 rejected cleanly
        var dsRgb = new DicomDataset(DicomTransferSyntax.ExplicitVRLittleEndian);
        dsRgb.Add(DicomTag.SOPClassUID, DicomUID.SecondaryCaptureImageStorage);
        dsRgb.Add(DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
        dsRgb.Add(DicomTag.Rows, (ushort)1);
        dsRgb.Add(DicomTag.Columns, (ushort)1);
        dsRgb.Add(DicomTag.SamplesPerPixel, (ushort)3);
        dsRgb.Add(DicomTag.PhotometricInterpretation, "RGB");
        dsRgb.Add(DicomTag.PlanarConfiguration, (ushort)0);
        dsRgb.Add(DicomTag.BitsAllocated, (ushort)8);
        dsRgb.Add(DicomTag.BitsStored, (ushort)8);
        dsRgb.Add(DicomTag.HighBit, (ushort)7);
        dsRgb.Add(DicomTag.PixelRepresentation, (ushort)0);
        var pxRgb = DicomPixelData.Create(dsRgb, true);
        pxRgb.AddFrame(new MemoryByteBuffer([1, 2, 3]));
        string pathRgb = Path.Combine(_tempDir, "rgb.dcm");
        new DicomFile(dsRgb).Save(pathRgb);
        Assert.Throws<DicomLoadException>(() => DicomImageLoader.Load(pathRgb));

        // Compressed transfer syntax rejected with friendly message
        var dsComp = new DicomDataset(DicomTransferSyntax.JPEG2000Lossless);
        dsComp.Add(DicomTag.SOPClassUID, DicomUID.CTImageStorage);
        dsComp.Add(DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
        dsComp.Add(DicomTag.Rows, (ushort)1);
        dsComp.Add(DicomTag.Columns, (ushort)1);
        dsComp.Add(DicomTag.SamplesPerPixel, (ushort)1);
        dsComp.Add(DicomTag.PhotometricInterpretation, "MONOCHROME2");
        dsComp.Add(DicomTag.BitsAllocated, (ushort)16);
        dsComp.Add(DicomTag.BitsStored, (ushort)16);
        dsComp.Add(DicomTag.HighBit, (ushort)15);
        dsComp.Add(DicomTag.PixelRepresentation, (ushort)0);
        var pxComp = DicomPixelData.Create(dsComp, true);
        pxComp.AddFrame(new MemoryByteBuffer([0, 0]));
        string pathComp = Path.Combine(_tempDir, "comp.dcm");
        new DicomFile(dsComp).Save(pathComp);
        var exComp = Assert.Throws<DicomLoadException>(() => DicomImageLoader.Load(pathComp));
        Assert.That(exComp!.Message, Does.Contain("Compressed DICOM").And.Contain("not supported"));
    }

    [Test]
    public void WindowLevel_Transform_Freehand_AndSidecar_EdgeCases()
    {
        // WindowLevelEngine array overload and parameter guards
        byte[] mapped = WindowLevelEngine.Apply([40.0, 300.0], 40.0, 400.0);
        Assert.That(mapped, Has.Length.EqualTo(2));
        Assert.Throws<ArgumentException>(() => WindowLevelEngine.Apply([1.0, 2.0], new byte[1], 40.0, 400.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => WindowLevelEngine.MapValue(0.0, double.NaN, 100.0));

        // ViewportTransform pan, zero viewport, invalid zoom
        var t = new ViewportTransform();
        t.PanBy(15, -20);
        Assert.That(t.OffsetX, Is.EqualTo(15));
        Assert.That(t.OffsetY, Is.EqualTo(-20));
        t.ZoomAroundCursor(new Point2D(0, 0), -2.0);
        Assert.That(t.Scale, Is.EqualTo(1.0));
        t.FitToViewport(0, 0, 100, 100);
        Assert.That(t.Scale, Is.EqualTo(1.0));

        // Freehand non-collinear RDP split, translate, single-point & empty hit test
        var fh = new FreehandAnnotation();
        Assert.That(fh.HitTest(new Point2D(0, 0), 3), Is.False);
        fh.AddPoint(new Point2D(0, 0));
        Assert.That(fh.HitTest(new Point2D(1, 1), 3), Is.True);
        fh.AddPoint(new Point2D(20, 30)); // sharp peak forces recursive RDP split
        fh.AddPoint(new Point2D(40, 0));  // collinear midpoint along (20,30)->(60,-30)
        fh.AddPoint(new Point2D(60, -30));
        fh.Simplify(epsilon: 1.5);
        Assert.That(fh.Points.Count, Is.EqualTo(3));
        fh.Translate(10, 5);
        Assert.That(fh.Points[0], Is.EqualTo(new Point2D(10, 5)));

        // Sidecar error paths
        Assert.ThrowsAsync<ArgumentException>(() => AnnotationSidecarStore.SaveAsync("", new AnnotationSidecarDocument()));
        Assert.ThrowsAsync<FileNotFoundException>(() => AnnotationSidecarStore.LoadAsync(Path.Combine(_tempDir, "nope.json")));
        string badJson = Path.Combine(_tempDir, "bad.json");
        File.WriteAllText(badJson, "{ broken");
        Assert.ThrowsAsync<InvalidDataException>(() => AnnotationSidecarStore.LoadAsync(badJson));
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public async Task MainViewModel_CoversToolToggles_Pan_Drawing_ExportAndLoadCommands()
    {
        string dcm = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "vm_full.dcm"),
            128, 128,
            unsigned16: Enumerable.Repeat((ushort)1064, 128 * 128).ToArray(),
            pixelSpacing: (0.5, 0.5));

        string outPng = Path.Combine(_tempDir, "cmd_out.png");
        string outJson = Path.ChangeExtension(outPng, ".json");
        var dialogs = new FakeDialogService
        {
            NextOpenPath = dcm,
            NextSavePath = outPng,
        };

        var vm = new MainViewModel(new DefaultDicomFileService(), dialogs);
        await vm.OpenFileCommand.ExecuteAsync(null);
        vm.UpdateViewportSize(512, 512);
        vm.FitToWindowCommand.Execute(null);
        vm.ResetViewCommand.Execute(null);

        // Exercise tool toggle properties + pan
        vm.IsPanToolActive = true;
        vm.HandlePointerDown(new Point2D(200, 200), true, false, false);
        vm.HandlePointerMove(new Point2D(210, 215), true, false, false);
        vm.HandlePointerMove(new Point2D(-5000, -5000), false, false, false);
        vm.HandlePointerUp();

        // Draw ellipse & freehand
        vm.IsEllipseToolActive = true;
        vm.HandlePointerDown(new Point2D(100, 100), true, false, false);
        vm.HandlePointerMove(new Point2D(160, 140), true, false, false);
        vm.HandlePointerUp();

        vm.IsFreehandToolActive = true;
        vm.HandlePointerDown(new Point2D(50, 50), true, false, false);
        vm.HandlePointerMove(new Point2D(70, 80), true, false, false);
        vm.HandlePointerMove(new Point2D(90, 50), true, false, false);
        vm.HandlePointerUp();

        vm.IsLineToolActive = true;
        vm.IsTextToolActive = true;
        vm.IsSelectToolActive = true;
        Assert.That(vm.Annotations, Has.Count.EqualTo(2));

        // ExportCommand + LoadAnnotationsCommand via dialog service
        await vm.ExportCommand.ExecuteAsync(null);
        Assert.That(File.Exists(outPng), Is.True);
        Assert.That(File.Exists(outJson), Is.True);

        vm.ClearAnnotationsCommand.Execute(null);
        dialogs.NextOpenPath = outJson;
        await vm.LoadAnnotationsCommand.ExecuteAsync(null);
        Assert.That(vm.Annotations, Has.Count.EqualTo(2));

        // Error warning path when loading non-existent annotation file
        Assert.That(await vm.LoadAnnotationsFromPathAsync(Path.Combine(_tempDir, "missing.json")), Is.False);
        Assert.That(dialogs.Warnings, Is.Not.Empty);
    }
}
