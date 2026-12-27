namespace PoleSurroundV1.Core.Stitching;

/// <summary>
/// Precomputed lookup table: for every output pixel, up to two camera samples and their blend weights.
/// Building it is the slow part; applying it to new frames is a fast gather.
/// </summary>
public sealed class StitchLut
{
    /// <summary>Marks an output pixel no camera sees.</summary>
    public const sbyte None = -1;

    /// <summary>Marks an output pixel covered by the pole marker (top-down view).</summary>
    public const sbyte Pole = -2;

    public int Width { get; }
    public int Height { get; }
    public int CameraCount { get; }

    /// <summary>Camera frame size the table was built for.</summary>
    public int SourceWidth { get; }

    public int SourceHeight { get; }

    public sbyte[] Cam0 { get; }
    public float[] U0 { get; }
    public float[] V0 { get; }

    /// <summary>Weight of the first sample; the second sample gets 1 - W0.</summary>
    public float[] W0 { get; }

    public sbyte[] Cam1 { get; }
    public float[] U1 { get; }
    public float[] V1 { get; }

    public StitchLut(int width, int height, int cameraCount, int sourceWidth, int sourceHeight)
    {
        Width = width;
        Height = height;
        CameraCount = cameraCount;
        SourceWidth = sourceWidth;
        SourceHeight = sourceHeight;
        int n = width * height;
        Cam0 = new sbyte[n];
        Cam1 = new sbyte[n];
        U0 = new float[n];
        V0 = new float[n];
        W0 = new float[n];
        U1 = new float[n];
        V1 = new float[n];
        Array.Fill(Cam0, None);
        Array.Fill(Cam1, None);
    }

    /// <summary>Share of output pixels at least one camera sees (pole marker counts as seen).</summary>
    public double Coverage()
    {
        int seen = 0;
        foreach (var c in Cam0)
            if (c != None)
                seen++;
        return (double)seen / Cam0.Length;
    }

    /// <summary>Share of output pixels blended from two cameras (the overlap / seam zones).</summary>
    public double OverlapShare()
    {
        int both = 0;
        foreach (var c in Cam1)
            if (c >= 0)
                both++;
        return (double)both / Cam1.Length;
    }
}
