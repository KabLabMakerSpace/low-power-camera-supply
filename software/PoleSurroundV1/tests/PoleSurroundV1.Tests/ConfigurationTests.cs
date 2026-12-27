using Microsoft.Extensions.Configuration;
using PoleSurroundV1.Core.Configuration;

namespace PoleSurroundV1.Tests;

public class ConfigurationTests
{
    [Fact]
    public void Shipped_appsettings_binds_to_a_valid_four_camera_rig()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var config = new ConfigurationBuilder().AddJsonFile(path).Build();
        var options = config.GetSection(PoleRigOptions.SectionName).Get<PoleRigOptions>()!;

        Assert.Empty(RigValidator.Validate(options));
        Assert.Equal(CaptureMode.Simulated, options.Mode);
        Assert.Equal(new[] { 0.0, 90, 180, 270 }, options.Cameras.Select(c => c.YawDeg));
        Assert.All(options.Cameras, c => Assert.Equal(LensModel.Equidistant, c.Lens));
    }

    [Fact]
    public void Validator_catches_duplicate_ids_and_missing_sources()
    {
        var o = TestRig.Options(CaptureMode.Ffmpeg);
        o.Cameras[1].Id = "front";
        o.Cameras[2].Source = "";

        var errors = RigValidator.Validate(o);

        Assert.Contains(errors, e => e.Contains("used twice"));
        Assert.Contains(errors, e => e.Contains("Source"));
    }

    [Fact]
    public void Validator_rejects_bad_numbers()
    {
        var o = TestRig.Options();
        o.Cameras[0].HfovDeg = 200;
        o.Cameras[1].TiltDeg = -95;
        o.CaptureWidth = 321;
        o.Panorama.MinElevationDeg = 30;

        var errors = RigValidator.Validate(o);

        Assert.True(errors.Count >= 4, string.Join(" | ", errors));
    }

    [Fact]
    public void Calibration_overrides_only_what_it_sets()
    {
        var baseline = TestRig.Camera("front", 0);
        var applied = new CameraCalibration { YawDeg = 2.5, TiltDeg = -20 }.ApplyTo(baseline);

        Assert.Equal(2.5, applied.YawDeg);
        Assert.Equal(-20, applied.TiltDeg);
        Assert.Equal(baseline.HfovDeg, applied.HfovDeg);
        Assert.Equal(baseline.Source, applied.Source);
    }

    [Fact]
    public void Calibration_file_round_trips()
    {
        var dir = Directory.CreateTempSubdirectory("pole-v1-cal-");
        try
        {
            var path = Path.Combine(dir.FullName, "sub", "calibration.json");
            CalibrationFile.Save(path, new Dictionary<string, CameraCalibration>
            {
                ["front"] = new() { YawDeg = 1.25, K1 = -0.02 },
            });

            var loaded = CalibrationFile.Load(path);

            Assert.Equal(1.25, loaded["FRONT"].YawDeg);
            Assert.Equal(-0.02, loaded["front"].K1);
            Assert.Null(loaded["front"].TiltDeg);
            Assert.Empty(CalibrationFile.Load(Path.Combine(dir.FullName, "missing.json")));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
