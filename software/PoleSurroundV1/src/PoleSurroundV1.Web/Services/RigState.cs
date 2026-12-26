using Microsoft.Extensions.Options;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Core.Geometry;

namespace PoleSurroundV1.Web.Services;

/// <summary>A consistent view of the rig: the enabled cameras with calibration applied, and their models.</summary>
public sealed record RigSnapshot(int Version, IReadOnlyList<CameraOptions> Cameras, IReadOnlyList<CameraModel> Models);

/// <summary>
/// Holds the configured rig plus calibration tweaks made on the Calibrate page. Every change bumps the
/// version, so the stitcher and the simulator rebuild what they cached.
/// </summary>
public sealed class RigState
{
    private readonly object _gate = new();
    private readonly ILogger<RigState> _logger;
    private Dictionary<string, CameraCalibration> _overrides;
    private RigSnapshot _current;

    public PoleRigOptions Options { get; }

    public string CalibrationPath { get; }

    public RigState(IOptions<PoleRigOptions> options, IHostEnvironment env, ILogger<RigState> logger)
    {
        _logger = logger;
        Options = options.Value;
        CalibrationPath = Path.IsPathRooted(Options.CalibrationFile)
            ? Options.CalibrationFile
            : Path.Combine(env.ContentRootPath, Options.CalibrationFile);

        try
        {
            _overrides = CalibrationFile.Load(CalibrationPath);
            if (_overrides.Count > 0)
                _logger.LogInformation("Loaded calibration for {Count} camera(s) from {Path}", _overrides.Count, CalibrationPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read calibration file {Path}; using appsettings values", CalibrationPath);
            _overrides = new(StringComparer.OrdinalIgnoreCase);
        }

        _current = Build(1);
    }

    public RigSnapshot Current => Volatile.Read(ref _current);

    /// <summary>All configured cameras (enabled or not) as configured in appsettings, before calibration.</summary>
    public IReadOnlyList<CameraOptions> ConfiguredCameras => Options.Cameras;

    public bool HasUnsavedChanges { get; private set; }

    public CameraOptions? Effective(string id)
    {
        var baseline = Options.Cameras.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));
        if (baseline is null)
            return null;
        lock (_gate)
            return _overrides.TryGetValue(baseline.Id, out var cal) ? cal.ApplyTo(baseline) : baseline;
    }

    public void Apply(string id, CameraCalibration calibration)
    {
        var baseline = Options.Cameras.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"No camera '{id}'.");
        var probe = calibration.ApplyTo(baseline);
        var problems = RigValidator.Validate(new PoleRigOptions
        {
            Mode = CaptureMode.Simulated,
            Cameras = [probe],
        });
        if (problems.Count > 0)
            throw new ArgumentException(string.Join(" ", problems));

        lock (_gate)
        {
            _overrides[baseline.Id] = calibration;
            HasUnsavedChanges = true;
            Volatile.Write(ref _current, Build(_current.Version + 1));
        }
    }

    public void ResetToConfigured()
    {
        lock (_gate)
        {
            _overrides.Clear();
            HasUnsavedChanges = true;
            Volatile.Write(ref _current, Build(_current.Version + 1));
        }
    }

    public void Save()
    {
        lock (_gate)
        {
            CalibrationFile.Save(CalibrationPath, _overrides);
            HasUnsavedChanges = false;
        }
        _logger.LogInformation("Saved calibration to {Path}", CalibrationPath);
    }

    private RigSnapshot Build(int version)
    {
        var cameras = Options.Cameras
            .Where(c => c.Enabled)
            .Select(c => _overrides.TryGetValue(c.Id, out var cal) ? cal.ApplyTo(c) : c)
            .ToList();
        var models = cameras
            .Select(c => new CameraModel(c, Options.CaptureWidth, Options.CaptureHeight))
            .ToList();
        return new RigSnapshot(version, cameras, models);
    }
}
