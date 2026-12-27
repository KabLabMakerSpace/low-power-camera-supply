using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoleSurroundV1.Core.Configuration;

/// <summary>Per-camera aiming values that override appsettings.json. Null means "keep the configured value".</summary>
public sealed record CameraCalibration
{
    public double? YawDeg { get; init; }
    public double? TiltDeg { get; init; }
    public double? RollDeg { get; init; }
    public double? HfovDeg { get; init; }
    public double? K1 { get; init; }
    public double? K2 { get; init; }
    public double? MountRadiusM { get; init; }
    public double? HeightM { get; init; }

    /// <summary>Returns a copy of <paramref name="baseline"/> with this calibration applied.</summary>
    public CameraOptions ApplyTo(CameraOptions baseline) => new()
    {
        Id = baseline.Id,
        Name = baseline.Name,
        Enabled = baseline.Enabled,
        Source = baseline.Source,
        Lens = baseline.Lens,
        YawDeg = YawDeg ?? baseline.YawDeg,
        TiltDeg = TiltDeg ?? baseline.TiltDeg,
        RollDeg = RollDeg ?? baseline.RollDeg,
        HfovDeg = HfovDeg ?? baseline.HfovDeg,
        K1 = K1 ?? baseline.K1,
        K2 = K2 ?? baseline.K2,
        MountRadiusM = MountRadiusM ?? baseline.MountRadiusM,
        HeightM = HeightM ?? baseline.HeightM,
    };

    public static CameraCalibration From(CameraOptions c) => new()
    {
        YawDeg = c.YawDeg,
        TiltDeg = c.TiltDeg,
        RollDeg = c.RollDeg,
        HfovDeg = c.HfovDeg,
        K1 = c.K1,
        K2 = c.K2,
        MountRadiusM = c.MountRadiusM,
        HeightM = c.HeightM,
    };
}

/// <summary>Reads and writes the calibration JSON file: { "cameras": { "front": { "yawDeg": 1.5, ... } } }.</summary>
public static class CalibrationFile
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private sealed class Document
    {
        public Dictionary<string, CameraCalibration> Cameras { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public static Dictionary<string, CameraCalibration> Load(string path)
    {
        if (!File.Exists(path))
            return new(StringComparer.OrdinalIgnoreCase);
        using var stream = File.OpenRead(path);
        var doc = JsonSerializer.Deserialize<Document>(stream, Json) ?? new Document();
        return new Dictionary<string, CameraCalibration>(doc.Cameras, StringComparer.OrdinalIgnoreCase);
    }

    public static void Save(string path, IReadOnlyDictionary<string, CameraCalibration> cameras)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        var doc = new Document { Cameras = new(cameras, StringComparer.OrdinalIgnoreCase) };
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(doc, Json));
        File.Move(temp, path, overwrite: true);
    }
}
