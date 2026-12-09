namespace MedView.Core.Imaging;

/// <summary>
/// Named window/level preset (editable clinical viewing ranges).
/// </summary>
public sealed record WindowLevelPreset(string Name, double Center, double Width);

public static class WindowLevelPresets
{
    public static List<WindowLevelPreset> CreateDefaults() =>
    [
        new("Soft tissue", 40.0, 400.0),
        new("Brain", 40.0, 80.0),
        new("Lung", -600.0, 1500.0),
        new("Bone", 400.0, 1800.0),
    ];
}
