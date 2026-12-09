using MedView.App.Services;
using MedView.App.ViewModels;

namespace MedView.Tests;

internal sealed class FakeDialogService : IDialogService
{
    public string? NextOpenPath { get; set; }
    public string? NextSavePath { get; set; }
    public string? NextPromptResult { get; set; }
    public List<string> Warnings { get; } = new();

    public string? PickOpenFile(string title, string filter) => NextOpenPath;
    public string? PickSaveFile(string title, string filter, string defaultFileName) => NextSavePath;
    public string? PromptText(string title, string prompt, string defaultText = "") => NextPromptResult;
    public void ShowWarning(string title, string message) => Warnings.Add(message);
}

public class ViewerViewModelTests
{
    private string _tempDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"medview_c3_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Test]
    public async Task LoadFile_PopulatesMetadataAndUpdatesWriteableBitmapInPlace()
    {
        ushort[] pixels = [24, 1024, 1064, 1424];
        string path = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "ct.dcm"),
            2, 2,
            unsigned16: pixels,
            pixelSpacing: (0.5, 0.5));

        var dialogs = new FakeDialogService { NextOpenPath = path };
        var vm = new MainViewModel(new DefaultDicomFileService(), dialogs);

        await vm.OpenFileCommand.ExecuteAsync(null);

        Assert.That(vm.HasImage, Is.True);
        Assert.That(vm.ModalityText, Is.EqualTo("CT"));
        Assert.That(vm.PixelSpacingText, Does.Contain("0.5"));
        Assert.That(vm.DisplayBitmap, Is.Not.Null);

        var initialBitmapRef = vm.DisplayBitmap;
        byte firstPixelBefore = vm.CurrentPixelBuffer[2];

        // Changing W/L must update pixels in place WITHOUT allocating a new WriteableBitmap
        vm.WindowCenter = 200;
        Assert.That(vm.DisplayBitmap, Is.SameAs(initialBitmapRef));
        Assert.That(vm.CurrentPixelBuffer[2], Is.Not.EqualTo(firstPixelBefore));
    }

    [Test]
    public async Task LoadFile_BadFile_ShowsFriendlyWarningWithoutCrash()
    {
        string bad = Path.Combine(_tempDir, "bad.dcm");
        await File.WriteAllTextAsync(bad, "bad");

        var dialogs = new FakeDialogService();
        var vm = new MainViewModel(new DefaultDicomFileService(), dialogs);

        bool loaded = await vm.LoadFileAsync(bad);
        Assert.That(loaded, Is.False);
        Assert.That(vm.HasImage, Is.False);
        Assert.That(dialogs.Warnings, Has.Count.EqualTo(1));
        Assert.That(dialogs.Warnings[0], Does.Contain("not a valid DICOM file"));
    }
}
