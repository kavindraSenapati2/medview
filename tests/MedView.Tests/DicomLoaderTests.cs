using System.Buffers.Binary;
using FellowOakDicom;
using FellowOakDicom.Imaging;
using FellowOakDicom.IO.Buffer;
using MedView.Core.Dicom;

namespace MedView.Tests;

internal static class SyntheticDicomFactory
{
    public static string WriteSyntheticDicom(
        string path,
        int rows,
        int cols,
        ushort[]? unsigned16 = null,
        short[]? signed16 = null,
        string modality = "CT",
        string photometric = "MONOCHROME2",
        double? rescaleSlope = 1.0,
        double? rescaleIntercept = -1024.0,
        double? windowCenter = null,
        double? windowWidth = null,
        (double Row, double Col)? pixelSpacing = null,
        int frames = 1)
    {
        var ds = new DicomDataset(DicomTransferSyntax.ExplicitVRLittleEndian);
        ds.Add(DicomTag.SOPClassUID, DicomUID.CTImageStorage);
        ds.Add(DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
        ds.Add(DicomTag.Modality, modality);
        ds.Add(DicomTag.Rows, (ushort)rows);
        ds.Add(DicomTag.Columns, (ushort)cols);
        ds.Add(DicomTag.SamplesPerPixel, (ushort)1);
        ds.Add(DicomTag.PhotometricInterpretation, photometric);
        ds.Add(DicomTag.BitsAllocated, (ushort)16);
        ds.Add(DicomTag.BitsStored, (ushort)16);
        ds.Add(DicomTag.HighBit, (ushort)15);
        ds.Add(DicomTag.PixelRepresentation, (ushort)(signed16 is not null ? 1 : 0));

        if (rescaleSlope.HasValue)
            ds.Add(DicomTag.RescaleSlope, rescaleSlope.Value);
        if (rescaleIntercept.HasValue)
            ds.Add(DicomTag.RescaleIntercept, rescaleIntercept.Value);
        if (windowCenter.HasValue)
            ds.Add(DicomTag.WindowCenter, windowCenter.Value);
        if (windowWidth.HasValue)
            ds.Add(DicomTag.WindowWidth, windowWidth.Value);
        if (pixelSpacing.HasValue)
            ds.Add(DicomTag.PixelSpacing, pixelSpacing.Value.Row, pixelSpacing.Value.Col);

        int count = rows * cols;
        var pixelData = DicomPixelData.Create(ds, true);
        for (int f = 0; f < frames; f++)
        {
            byte[] bytes = new byte[count * 2];
            for (int i = 0; i < count; i++)
            {
                if (signed16 is not null)
                    BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2, 2), signed16[i]);
                else
                    BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i * 2, 2), unsigned16![i]);
            }
            pixelData.AddFrame(new MemoryByteBuffer(bytes));
        }

        new DicomFile(ds).Save(path);
        return path;
    }
}

public class DicomLoaderTests
{
    private string _tempDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"medview_c1_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Test]
    public void Load_Unsigned16BitWithSlopeIntercept_ComputesExactRescaledValues()
    {
        ushort[] pixels = [24, 1024, 1064, 1424];
        string path = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "u16.dcm"),
            2, 2,
            unsigned16: pixels,
            rescaleSlope: 1.0,
            rescaleIntercept: -1024.0,
            pixelSpacing: (0.5, 0.75));

        DicomImageData data = DicomImageLoader.Load(path);

        Assert.That(data.Rows, Is.EqualTo(2));
        Assert.That(data.Columns, Is.EqualTo(2));
        Assert.That(data.IsSigned, Is.False);
        Assert.That(data.RescaledValues, Is.EqualTo(new[] { -1000.0, 0.0, 40.0, 400.0 }));
        Assert.That(data.RowSpacingMm, Is.EqualTo(0.5));
        Assert.That(data.ColumnSpacingMm, Is.EqualTo(0.75));
    }

    [Test]
    public void Load_Signed16BitAndMonochrome1_PreservesNegativesAndFlagsInversion()
    {
        short[] pixels = [-1000, -50, 40, 500];
        string path = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "s16.dcm"),
            2, 2,
            signed16: pixels,
            photometric: "MONOCHROME1",
            rescaleSlope: 2.0,
            rescaleIntercept: 10.0,
            windowCenter: 100.0,
            windowWidth: 500.0);

        DicomImageData data = DicomImageLoader.Load(path);

        Assert.That(data.IsSigned, Is.True);
        Assert.That(data.IsMonochrome1, Is.True);
        Assert.That(data.HasFileWindow, Is.True);
        Assert.That(data.DefaultWindowCenter, Is.EqualTo(100.0));
        Assert.That(data.DefaultWindowWidth, Is.EqualTo(500.0));
        Assert.That(data.RescaledValues, Is.EqualTo(new[] { -1990.0, -90.0, 90.0, 1010.0 }));
    }

    [Test]
    public void Load_MissingWindowAndMissingPixelSpacing_AppliesSensibleDefaults()
    {
        ushort[] ctPixels = [500, 1000, 1200, 1500];
        string ctPath = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "ct_def.dcm"),
            2, 2,
            unsigned16: ctPixels,
            modality: "CT",
            pixelSpacing: null);

        DicomImageData ct = DicomImageLoader.Load(ctPath);
        Assert.That(ct.HasFileWindow, Is.False);
        Assert.That(ct.DefaultWindowCenter, Is.EqualTo(40.0));
        Assert.That(ct.DefaultWindowWidth, Is.EqualTo(400.0));
        Assert.That(ct.HasPixelSpacing, Is.False);
        Assert.That(ct.RowSpacingMm, Is.Null);
        Assert.That(ct.ColumnSpacingMm, Is.Null);

        ushort[] mrPixels = [100, 200, 300, 500];
        string mrPath = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "mr_def.dcm"),
            2, 2,
            unsigned16: mrPixels,
            modality: "MR",
            rescaleSlope: 1.0,
            rescaleIntercept: 0.0);

        DicomImageData mr = DicomImageLoader.Load(mrPath);
        Assert.That(mr.DefaultWindowCenter, Is.EqualTo(300.0));
        Assert.That(mr.DefaultWindowWidth, Is.EqualTo(400.0));
    }

    [Test]
    public void Load_MultiFrame_ReadsFirstFrameAndReportsFrameCount()
    {
        ushort[] pixels = [1024, 1064, 1100, 1200];
        string path = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "multi.dcm"),
            2, 2,
            unsigned16: pixels,
            frames: 2);

        DicomImageData data = DicomImageLoader.Load(path);
        Assert.That(data.FrameCount, Is.EqualTo(2));
        Assert.That(data.RescaledValues.Length, Is.EqualTo(4));
    }

    [Test]
    public void Load_NonDicomOrMissingFile_ThrowsFriendlyDicomLoadException()
    {
        Assert.Throws<DicomLoadException>(() => DicomImageLoader.Load(Path.Combine(_tempDir, "missing.dcm")));

        string textPath = Path.Combine(_tempDir, "fake.dcm");
        File.WriteAllText(textPath, "This is plain text, not DICOM.");
        var ex = Assert.Throws<DicomLoadException>(() => DicomImageLoader.Load(textPath));
        Assert.That(ex!.Message, Does.Contain("not a valid DICOM file"));
    }
}
