namespace PoleSurroundV1.Core.Configuration;

/// <summary>Checks a <see cref="PoleRigOptions"/> for values that would break capture or stitching.</summary>
public static class RigValidator
{
    public static IReadOnlyList<string> Validate(PoleRigOptions o)
    {
        var errors = new List<string>();

        if (o.CaptureWidth < 16 || o.CaptureHeight < 16)
            errors.Add("CaptureWidth and CaptureHeight must be at least 16.");
        if (o.CaptureWidth % 2 != 0 || o.CaptureHeight % 2 != 0)
            errors.Add("CaptureWidth and CaptureHeight must be even (ffmpeg scaling).");
        if (o.CaptureFps <= 0 || o.CaptureFps > 30)
            errors.Add("CaptureFps must be between 0 and 30.");
        if (o.OutputFps <= 0 || o.OutputFps > 30)
            errors.Add("OutputFps must be between 0 and 30.");
        if (o.JpegQuality is < 1 or > 100)
            errors.Add("JpegQuality must be between 1 and 100.");
        if (o.FeatherFraction is <= 0 or > 0.5)
            errors.Add("FeatherFraction must be above 0 and at most 0.5.");

        if (o.Panorama.Width < 64 || o.Panorama.Height < 16)
            errors.Add("Panorama size is too small.");
        if (o.Panorama.MinElevationDeg >= o.Panorama.MaxElevationDeg
            || o.Panorama.MinElevationDeg < -89 || o.Panorama.MaxElevationDeg > 89)
            errors.Add("Panorama elevations must satisfy -89 <= MinElevationDeg < MaxElevationDeg <= 89.");
        if (o.Panorama.SceneDistanceM <= 0.5)
            errors.Add("Panorama.SceneDistanceM must be more than 0.5 m.");
        if (o.TopDown.SizePx < 64)
            errors.Add("TopDown.SizePx must be at least 64.");
        if (o.TopDown.RangeM <= 0)
            errors.Add("TopDown.RangeM must be positive.");

        if (o.Cameras.Count == 0)
            errors.Add("Configure at least one camera under PoleRig:Cameras.");
        if (o.Cameras.Count > 8)
            errors.Add("At most 8 cameras are supported.");

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in o.Cameras)
        {
            var label = string.IsNullOrWhiteSpace(c.Id) ? "(no id)" : c.Id;
            if (string.IsNullOrWhiteSpace(c.Id))
                errors.Add("Every camera needs an Id.");
            else if (!c.Id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_'))
                errors.Add($"Camera id '{c.Id}' may only use letters, digits, '-' and '_'.");
            else if (!ids.Add(c.Id))
                errors.Add($"Camera id '{c.Id}' is used twice.");

            if (c.HfovDeg is <= 10 or >= 179)
                errors.Add($"Camera {label}: HfovDeg must be between 10 and 179.");
            if (c.Lens == LensModel.Rectilinear && c.HfovDeg >= 170)
                errors.Add($"Camera {label}: a rectilinear lens needs HfovDeg under 170.");
            if (c.TiltDeg is < -89 or > 89)
                errors.Add($"Camera {label}: TiltDeg must be between -89 and 89.");
            if (c.HeightM <= 0)
                errors.Add($"Camera {label}: HeightM must be above 0.");
            if (c.MountRadiusM < 0)
                errors.Add($"Camera {label}: MountRadiusM can't be negative.");
            if (o.Mode == CaptureMode.Ffmpeg && c.Enabled && string.IsNullOrWhiteSpace(c.Source))
                errors.Add($"Camera {label}: Source (RTSP URL or file) is required in Ffmpeg mode.");
        }

        if (o.Cameras.Count(c => c.Enabled) == 0 && o.Cameras.Count > 0)
            errors.Add("At least one camera must be enabled.");

        return errors;
    }
}
