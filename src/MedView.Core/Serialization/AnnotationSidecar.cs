using System.Text.Json;
using MedView.Core.Annotations;

namespace MedView.Core.Serialization;

/// <summary>
/// De-identified JSON sidecar metadata and polymorphic annotations saved alongside exported PNGs.
/// Patient identifiers (name, ID, birth date) are strictly excluded.
/// </summary>
public sealed class AnnotationSidecarDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public string SourceFileName { get; set; } = string.Empty;

    public string Modality { get; set; } = string.Empty;

    public double WindowCenter { get; set; }

    public double WindowWidth { get; set; }

    public bool Invert { get; set; }

    public double? RowSpacingMm { get; set; }

    public double? ColumnSpacingMm { get; set; }

    public List<AnnotationBase> Annotations { get; set; } = new();

    public DateTimeOffset SavedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public static class AnnotationSidecarStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static async Task SaveAsync(
        string jsonFilePath,
        AnnotationSidecarDocument document,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(jsonFilePath))
            throw new ArgumentException("Output JSON path is required.", nameof(jsonFilePath));

        // Always strip directory path if someone passed a full path.
        document.SourceFileName = Path.GetFileName(document.SourceFileName);

        string? dir = Path.GetDirectoryName(jsonFilePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        string json = JsonSerializer.Serialize(document, JsonOptions);
        await File.WriteAllTextAsync(jsonFilePath, json, ct).ConfigureAwait(false);
    }

    public static async Task<AnnotationSidecarDocument> LoadAsync(
        string jsonFilePath,
        CancellationToken ct = default)
    {
        if (!File.Exists(jsonFilePath))
            throw new FileNotFoundException($"Annotation file '{Path.GetFileName(jsonFilePath)}' was not found.", jsonFilePath);

        string json = await File.ReadAllTextAsync(jsonFilePath, ct).ConfigureAwait(false);
        AnnotationSidecarDocument? doc;
        try
        {
            doc = JsonSerializer.Deserialize<AnnotationSidecarDocument>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Annotation JSON file is invalid: {ex.Message}", ex);
        }

        if (doc is null)
            throw new InvalidDataException("Annotation JSON file was empty.");
        if (doc.SchemaVersion != AnnotationSidecarDocument.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"Unsupported annotation schemaVersion {doc.SchemaVersion} (expected {AnnotationSidecarDocument.CurrentSchemaVersion}).");
        }

        doc.Annotations ??= new List<AnnotationBase>();
        return doc;
    }
}
