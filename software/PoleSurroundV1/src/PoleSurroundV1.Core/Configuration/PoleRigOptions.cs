namespace PoleSurroundV1.Core.Configuration;

/// <summary>Where camera frames come from.</summary>
public enum CaptureMode
{
    /// <summary>Renders a synthetic yard around the pole. Needs no cameras or ffmpeg.</summary>
    Simulated,

    /// <summary>Reads each camera's <see cref="CameraOptions.Source"/> (RTSP URL or video file) through ffmpeg.</summary>
    Ffmpeg,
}

/// <summary>How a camera lens maps view angles to pixels.</summary>
public enum LensModel
{
    /// <summary>Fisheye-like: pixel distance from centre grows with the view angle. Closest to the Wyze Cam v3 lens.</summary>
    Equidistant,

    /// <summary>Ideal pinhole lens with straight lines kept straight.</summary>
    Rectilinear,
}

/// <summary>The "PoleRig" section of appsettings.json.</summary>
public sealed class PoleRigOptions
{
    public const string SectionName = "PoleRig";

    public CaptureMode Mode { get; set; } = CaptureMode.Simulated;

    /// <summary>ffmpeg executable name or full path (for example C:\ffmpeg\bin\ffmpeg.exe).</summary>
    public string FfmpegPath { get; set; } = "ffmpeg";

    /// <summary>Every camera is scaled to this size before stitching.</summary>
    public int CaptureWidth { get; set; } = 640;

    public int CaptureHeight { get; set; } = 360;

    public double CaptureFps { get; set; } = 10;

    /// <summary>Frames per second of the stitched feeds.</summary>
    public double OutputFps { get; set; } = 10;

    public int JpegQuality { get; set; } = 80;

    /// <summary>
    /// Compass heading, in degrees clockwise from north, that the T-post stud face (camera yaw 0) points to.
    /// Used for the compass labels and for the north-up option.
    /// </summary>
    public double RigHeadingDeg { get; set; }

    /// <summary>Calibration tweaks saved from the Calibrate page. Relative paths are under the app's content root.</summary>
    public string CalibrationFile { get; set; } = "App_Data/calibration.json";

    /// <summary>Share of the image width/height over which a camera fades out at its edges when blending.</summary>
    public double FeatherFraction { get; set; } = 0.12;

    public PanoramaOptions Panorama { get; set; } = new();

    public TopDownOptions TopDown { get; set; } = new();

    public SimulationOptions Simulation { get; set; } = new();

    public List<CameraOptions> Cameras { get; set; } = [];
}

/// <summary>One Wyze Cam v3 on the 4-way collar.</summary>
public sealed class CameraOptions
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public bool Enabled { get; set; } = true;

    /// <summary>RTSP URL (from docker-wyze-bridge or Wyze RTSP firmware) or a local video file for replay.</summary>
    public string Source { get; set; } = "";

    /// <summary>Direction the lens points, degrees clockwise from the T-post stud face, seen from above.</summary>
    public double YawDeg { get; set; }

    /// <summary>Up/down aim. Negative points the lens below the horizon. About -30 suits the bird's-eye view.</summary>
    public double TiltDeg { get; set; } = -30;

    public double RollDeg { get; set; }

    /// <summary>Horizontal field of view of the captured image.</summary>
    public double HfovDeg { get; set; } = 114;

    public LensModel Lens { get; set; } = LensModel.Equidistant;

    /// <summary>Radial distortion terms applied on top of <see cref="Lens"/>. Leave 0 until calibrated.</summary>
    public double K1 { get; set; }

    public double K2 { get; set; }

    /// <summary>Horizontal distance from the T-post centreline to the lens, in metres.</summary>
    public double MountRadiusM { get; set; } = 0.10;

    /// <summary>Height of the lens above the ground, in metres.</summary>
    public double HeightM { get; set; } = 1.5;
}

/// <summary>The 360 surround strip: equirectangular, columns are compass angle, rows are elevation.</summary>
public sealed class PanoramaOptions
{
    public int Width { get; set; } = 1440;

    public int Height { get; set; } = 240;

    public double MinElevationDeg { get; set; } = -60;

    public double MaxElevationDeg { get; set; } = 2;

    /// <summary>
    /// Distance at which the cameras' views are lined up. Anything near this distance stitches cleanly;
    /// much nearer objects show a small seam because the lenses are ~10 cm apart.
    /// </summary>
    public double SceneDistanceM { get; set; } = 8;

    /// <summary>Put north in the middle of the strip instead of the stud face.</summary>
    public bool NorthUp { get; set; }
}

/// <summary>Bird's-eye view of the ground around the pole.</summary>
public sealed class TopDownOptions
{
    public int SizePx { get; set; } = 800;

    /// <summary>Metres from the pole to the edge of the square.</summary>
    public double RangeM { get; set; } = 5;

    /// <summary>Radius of the grey pole marker drawn in the middle.</summary>
    public double PoleMarkerRadiusM { get; set; } = 0.15;

    /// <summary>Rotate so north is at the top instead of the stud face.</summary>
    public bool NorthUp { get; set; }
}

/// <summary>The synthetic yard used in <see cref="CaptureMode.Simulated"/>.</summary>
public sealed class SimulationOptions
{
    /// <summary>A painted fence ring at this distance. Match it to <see cref="PanoramaOptions.SceneDistanceM"/> for seamless output.</summary>
    public double WallDistanceM { get; set; } = 8;

    public double WallHeightM { get; set; } = 2.5;

    /// <summary>A red ball that circles the pole so the feeds visibly move.</summary>
    public bool ShowMovingMarker { get; set; } = true;

    public double MarkerOrbitM { get; set; } = 3;

    public double MarkerPeriodS { get; set; } = 16;
}
