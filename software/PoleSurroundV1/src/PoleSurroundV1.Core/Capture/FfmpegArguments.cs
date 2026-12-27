using System.Globalization;

namespace PoleSurroundV1.Core.Capture;

/// <summary>Builds the ffmpeg command line that turns one camera stream into raw RGB frames on stdout.</summary>
public static class FfmpegArguments
{
    public static bool IsNetworkStream(string source) =>
        source.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase)
        || source.StartsWith("rtsps://", StringComparison.OrdinalIgnoreCase)
        || source.StartsWith("rtmp://", StringComparison.OrdinalIgnoreCase)
        || source.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || source.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        || source.StartsWith("srt://", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Arguments for <c>ffmpeg</c>: read <paramref name="source"/>, drop audio, resample to
    /// <paramref name="fps"/>, scale to exactly width x height, and write packed rgb24 to stdout.
    /// RTSP is pulled over TCP with minimal buffering. A local file is played at real speed on a loop,
    /// so recorded clips can stand in for live cameras.
    /// </summary>
    public static IReadOnlyList<string> Build(string source, int width, int height, double fps)
    {
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("A source is required.", nameof(source));

        var args = new List<string> { "-hide_banner", "-loglevel", "error", "-nostdin" };
        if (source.StartsWith("rtsp", StringComparison.OrdinalIgnoreCase))
        {
            args.AddRange(["-rtsp_transport", "tcp", "-fflags", "nobuffer", "-flags", "low_delay", "-timeout", "10000000"]);
        }
        else if (!IsNetworkStream(source))
        {
            args.AddRange(["-re", "-stream_loop", "-1"]);
        }

        string f = fps.ToString("0.###", CultureInfo.InvariantCulture);
        args.AddRange(
        [
            "-i", source,
            "-an",
            "-vf", $"fps={f},scale={width}:{height}:flags=bilinear",
            "-pix_fmt", "rgb24",
            "-f", "rawvideo",
            "pipe:1",
        ]);
        return args;
    }

    /// <summary>Hides the password part of an RTSP URL for logs and the web page.</summary>
    public static string Redact(string source)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.UserInfo))
            return source;
        var user = uri.UserInfo.Split(':')[0];
        var builder = new UriBuilder(uri) { UserName = user, Password = "****" };
        return builder.Uri.ToString();
    }
}
