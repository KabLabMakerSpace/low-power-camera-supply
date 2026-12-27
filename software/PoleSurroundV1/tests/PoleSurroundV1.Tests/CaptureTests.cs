using System.Diagnostics;
using PoleSurroundV1.Core.Capture;

namespace PoleSurroundV1.Tests;

public class CaptureTests
{
    [Fact]
    public void Rtsp_sources_are_pulled_over_tcp_and_scaled_to_raw_rgb()
    {
        var args = FfmpegArguments.Build("rtsp://192.168.1.50:8554/pole-front", 640, 360, 10);

        Assert.Equal("tcp", args[args.ToList().IndexOf("-rtsp_transport") + 1]);
        Assert.Contains("fps=10,scale=640:360:flags=bilinear", args);
        Assert.Equal("rgb24", args[args.ToList().IndexOf("-pix_fmt") + 1]);
        Assert.Equal("pipe:1", args[^1]);
        Assert.DoesNotContain("-stream_loop", args);
    }

    [Fact]
    public void Video_files_loop_at_real_speed()
    {
        var args = FfmpegArguments.Build(@"C:\clips\front.mp4", 320, 180, 7.5);
        Assert.Contains("-re", args);
        Assert.Contains("-stream_loop", args);
        Assert.Contains("fps=7.5,scale=320:180:flags=bilinear", args);
        Assert.DoesNotContain("-rtsp_transport", args);
    }

    [Fact]
    public void Redact_hides_the_password_in_a_url()
    {
        var shown = FfmpegArguments.Redact("rtsp://admin:hunter2@192.168.1.50/live");
        Assert.DoesNotContain("hunter2", shown);
        Assert.Contains("admin", shown);
        Assert.Equal("rtsp://localhost:8554/pole-front", FfmpegArguments.Redact("rtsp://localhost:8554/pole-front"));
    }

    [Fact]
    public async Task Reader_returns_whole_frames_then_stops_at_the_end()
    {
        var data = new byte[12 * 2];
        for (int i = 0; i < data.Length; i++)
            data[i] = (byte)i;
        using var stream = new MemoryStream(data);
        var buffer = new byte[12];

        Assert.True(await RawFrameReader.ReadFrameAsync(stream, buffer, CancellationToken.None));
        Assert.Equal(0, buffer[0]);
        Assert.True(await RawFrameReader.ReadFrameAsync(stream, buffer, CancellationToken.None));
        Assert.Equal(12, buffer[0]);
        Assert.False(await RawFrameReader.ReadFrameAsync(stream, buffer, CancellationToken.None));
    }

    [Fact]
    public async Task Reader_complains_about_a_cut_off_frame()
    {
        using var stream = new MemoryStream(new byte[7]);
        await Assert.ThrowsAsync<EndOfStreamException>(
            () => RawFrameReader.ReadFrameAsync(stream, new byte[12], CancellationToken.None));
    }

    [Fact]
    public async Task Ffmpeg_turns_a_video_file_into_frames_of_the_configured_size()
    {
        if (!FfmpegAvailable())
            return; // ffmpeg is optional; the app's Simulated mode does not need it.

        var dir = Directory.CreateTempSubdirectory("pole-v1-");
        try
        {
            var clip = Path.Combine(dir.FullName, "clip.mp4");
            var make = Process.Start(new ProcessStartInfo("ffmpeg",
                ["-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc=size=1280x720:rate=15", "-t", "2", "-pix_fmt", "yuv420p", clip])
            {
                RedirectStandardError = true,
            })!;
            await make.WaitForExitAsync();
            Assert.Equal(0, make.ExitCode);

            var psi = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in FfmpegArguments.Build(clip, 160, 90, 10))
                psi.ArgumentList.Add(a);
            using var proc = Process.Start(psi)!;
            var buffer = new byte[160 * 90 * 3];
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            for (int i = 0; i < 3; i++)
                Assert.True(await RawFrameReader.ReadFrameAsync(proc.StandardOutput.BaseStream, buffer, timeout.Token));
            Assert.Contains(buffer, b => b != 0);
            proc.Kill(entireProcessTree: true);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    private static bool FfmpegAvailable()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("ffmpeg", "-version") { RedirectStandardOutput = true });
            p!.WaitForExit(5000);
            return p.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
