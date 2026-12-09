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

    [Test]
    public async Task RightDragPresetsInvertAndReset_AdjustWindowLevelCleanly()
    {
        ushort[] pixels = [24, 1024, 1064, 1424];
        string path = SyntheticDicomFactory.WriteSyntheticDicom(
            Path.Combine(_tempDir, "ct_wl.dcm"),
            2, 2,
            unsigned16: pixels);

        var vm = new MainViewModel(new DefaultDicomFileService(), new FakeDialogService());
        await vm.LoadFileAsync(path);

        // Apply Bone preset
        vm.SelectedPreset = vm.Presets.Single(p => p.Name == "Bone");
        Assert.That(vm.WindowCenter, Is.EqualTo(400.0));
        Assert.That(vm.WindowWidth, Is.EqualTo(1800.0));

        // Right-button drag modifies Width (dx) and Center (dy)
        double oldWidth = vm.WindowWidth;
        double oldCenter = vm.WindowCenter;
        vm.HandlePointerDown(new MedView.Core.Geometry.Point2D(100, 100), leftButton: false, middleButton: false, rightButton: true);
        vm.HandlePointerMove(new MedView.Core.Geometry.Point2D(125, 115), leftButton: false, middleButton: false, rightButton: true);
        vm.HandlePointerUp();

        Assert.That(vm.WindowWidth, Is.GreaterThan(oldWidth));
        Assert.That(vm.WindowCenter, Is.GreaterThan(oldCenter));

        // Invert flips pixels and Reset restores default (40 / 400)
        byte beforeInv = vm.CurrentPixelBuffer[1];
        vm.InvertDisplay = true;
        Assert.That(vm.CurrentPixelBuffer[1], Is.EqualTo((byte)(255 - beforeInv)));

        vm.ResetWindowLevelCommand.Execute(null);
        Assert.That(vm.WindowCenter, Is.EqualTo(40.0));
        Assert.That(vm.WindowWidth, Is.EqualTo(400.0));
        Assert.That(vm.InvertDisplay, Is.False);
    }
}
